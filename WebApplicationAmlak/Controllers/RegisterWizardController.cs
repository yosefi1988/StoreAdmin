using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using WebApplicationAmlak.Models;
using WebApplicationAmlak.Models.ViewModels.Wizard;

#pragma warning disable CS0105 // The using directive for 'System' appeared previously in this namespace
using System;
#pragma warning restore CS0105 // The using directive for 'System' appeared previously in this namespace
#pragma warning disable CS0105 // The using directive for 'System.Linq' appeared previously in this namespace
using System.Linq;
#pragma warning restore CS0105 // The using directive for 'System.Linq' appeared previously in this namespace
using System.Threading.Tasks;
#pragma warning disable CS0105 // The using directive for 'System.Web.Mvc' appeared previously in this namespace
using System.Web.Mvc;
#pragma warning restore CS0105 // The using directive for 'System.Web.Mvc' appeared previously in this namespace
#pragma warning disable CS0105 // The using directive for 'WebApplicationAmlak.Models' appeared previously in this namespace
using WebApplicationAmlak.Models;
#pragma warning restore CS0105 // The using directive for 'WebApplicationAmlak.Models' appeared previously in this namespace
using WebApplicationAmlak.Services;
#pragma warning disable CS0105 // The using directive for 'WebApplicationAmlak.Models' appeared previously in this namespace
using WebApplicationAmlak.Models;
#pragma warning restore CS0105 // The using directive for 'WebApplicationAmlak.Models' appeared previously in this namespace
using System.Transactions;

namespace WebApplicationAmlak.Controllers
{
    public class RegisterWizardController : Controller
    {
        private readonly IOtpSender _otpSender;
        private readonly OtpService _otpService;

        public RegisterWizardController()
        {
            // 🔑 تنها جایی که پیاده‌سازی انتخاب میشه
            _otpSender = new MockOtpSender();
            //_otpSender = new KavenegarSmsSender();

            _otpService = new OtpService();
        }

        public ActionResult Index() => View();

        // ========== قدم ۲: ارسال OTP ==========
        [HttpPost]
        public async Task<JsonResult> SendOtp(string mobile)
        {
            if (string.IsNullOrWhiteSpace(mobile) || mobile.Length < 10)
                return Json(new { success = false, message = "شماره موبایل نامعتبر" });

            using (var db = new DataClassesDatabaseDataContextDataContext())
            {
                if (db.X_Users.Any(u => u.MobileNumber == mobile && u.IsActive))
                    return Json(new { success = false, message = "این شماره قبلاً ثبت‌نام کرده" });
            }

            var code = _otpService.GenerateCode();
            _otpService.Save(mobile, code);

            await _otpSender.SendAsync(mobile, code, OtpChannel.Sms);

            return Json(new { success = true, message = "کد ارسال شد" });
        }

        // ========== قدم ۲: تأیید OTP ==========
        [HttpPost]
        public JsonResult VerifyOtp(string mobile, string code)
        {
            var result = _otpService.Verify(mobile, code);

            switch (result)
            {
                case OtpVerifyResult.Success:
                    return Json(new { success = true });
                case OtpVerifyResult.Expired:
                    return Json(new { success = false, message = "کد منقضی شده" });
                case OtpVerifyResult.TooManyAttempts:
                    return Json(new { success = false, message = "تعداد تلاش بیش از حد" });
                default:
                    return Json(new { success = false, message = "کد نامعتبر" });
            }
        }

        // ========== قدم ۴: ثبت نهایی ==========
        //[HttpPost]
        //public JsonResult Save(RegisterWizardViewModel model)
        //{
        //    try
        //    {
        //        if (model == null || string.IsNullOrWhiteSpace(model.MobileNumber))
        //            return Json(new { success = false, message = "اطلاعات ناقص" });

        //        if (string.IsNullOrWhiteSpace(model.Password) || model.Password.Length < 6)
        //            return Json(new { success = false, message = "رمز حداقل ۶ کاراکتر" });

        //        using (var db = new DataClassesDatabaseDataContextDataContext())
        //        {
        //            if (db.X_Users.Any(u => u.MobileNumber == model.MobileNumber && u.IsActive))
        //                return Json(new { success = false, message = "قبلاً ثبت‌نام کرده" });

        //            var user = new X_User
        //            {
        //                UserName = model.UserName ?? model.MobileNumber,
        //                MobileNumber = model.MobileNumber,
        //                Email = model.Email,
        //                //PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password),
        //                PasswordHash = PasswordHasher.Hash(model.Password), // ← اینجا
        //                IsActive = true,
        //                CreatedAt = DateTime.Now
        //            };
        //            db.X_Users.InsertOnSubmit(user);
        //            db.SubmitChanges();

        //            // نقش پیش‌فرض = User
        //            db.X_UserRoles.InsertOnSubmit(new X_UserRole
        //            {
        //                FK_UserId = user.UserId,
        //                FK_RoleId = 2
        //            });
        //            db.SubmitChanges();

        //            return Json(new { success = true, userId = user.UserId });
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        return Json(new { success = false, message = "خطا: " + ex.Message });
        //    }
        //}

 
        [HttpPost]
        public JsonResult Save(RegisterWizardViewModel model)
        {
            try
            {
                // ---------- اعتبارسنجی ورودی ----------
                if (model == null || string.IsNullOrWhiteSpace(model.MobileNumber))
                    return Json(new { success = false, message = "اطلاعات ناقص" });

                if (string.IsNullOrWhiteSpace(model.Password) || model.Password.Length < 6)
                    return Json(new { success = false, message = "رمز حداقل ۶ کاراکتر" });

                model.StoreSettingId = 1;
                if (model.StoreSettingId <= 0)
                    return Json(new { success = false, message = "فروشگاه انتخاب نشده است" });

                using (var db = new DataClassesDatabaseDataContextDataContext())
                {
                    // ---------- بررسی تکراری نبودن موبایل ----------
                    if (db.X_Users.Any(u => u.MobileNumber == model.MobileNumber && u.IsActive))
                        return Json(new { success = false, message = "قبلاً ثبت‌نام کرده" });

                    // ---------- بررسی وجود فروشگاه ----------
                    var storeExists = db.X_StoreSettings.Any(s => s.StoreSettingId == model.StoreSettingId);
                    if (!storeExists)
                        return Json(new { success = false, message = "فروشگاه معتبر نیست" });

                    // ---------- تراکنش ----------
                    using (var scope = new TransactionScope())
                    {
                        // 1) ایجاد کاربر
                        var user = new X_User
                        {
                            UserName = model.UserName ?? model.MobileNumber,
                            MobileNumber = model.MobileNumber,
                            Email = model.Email,
                            PasswordHash = PasswordHasher.Hash(model.Password),
                            IsActive = true,
                            CreatedAt = DateTime.Now
                        };
                        db.X_Users.InsertOnSubmit(user);

                        // 2) نقش عمومی کاربر — با navigation property به جای FK دستی
                        db.X_UserRoles.InsertOnSubmit(new X_UserRole
                        {
                            X_User = user,     // ← LINQ to SQL خودش FK را بعد از insert پر می‌کند
                            FK_RoleId = 2
                        });

                        // 3) عضویت در فروشگاه
                        db.X_UserStoreSettings.InsertOnSubmit(new X_UserStoreSetting
                        {
                            X_User = user,
                            FK_StoreSettingId = model.StoreSettingId,
                            RoleInStore = "Owner",
                            IsPrimary = true,
                            IsActive = true,
                            JoinedAt = DateTime.Now,
                            LeftAt = null
                        });

                        // 4) همه چیز در یک تراکنش ذخیره می‌شود
                        db.SubmitChanges();

                        scope.Complete();

                        return Json(new
                        {
                            success = true,
                            userId = user.UserId,
                            storeSettingId = model.StoreSettingId
                        });
                    }
                }
            }
#pragma warning disable CS0168 // The variable 'ex' is declared but never used
            catch (Exception ex)
#pragma warning restore CS0168 // The variable 'ex' is declared but never used
            {
                // ⚠️ حتماً لاگ کنید
                // Logger.Error("RegisterWizard.Save failed", ex);

                return Json(new
                {
                    success = false,
                    message = "خطا در ثبت‌نام"
                });
            }
        
        }
    }
}