using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using WebApplicationStoreAdmin.Models;
using WebApplicationStoreAdmin.Models.ViewModel;

namespace WebApplicationStoreAdmin.Controllers
{
    public class StoreDetailsController : Controller
    {
        public ActionResult Index()
        {
            var db = new DataClassesDatabaseDataContext();
            var model = db.X_StoreSettings.ToList();
            return View(model);
        }

        public ActionResult Details(int id)
        {
            var db = new DataClassesDatabaseDataContext();
            var item = db.X_StoreSettings.FirstOrDefault(x => x.StoreSettingId == id);
            if (item == null) return HttpNotFound();
            return View(item);
        }

        #region Create

        public ActionResult Create()
        {
            var db = new DataClassesDatabaseDataContext();
            ViewBag.FK_CountryId = new SelectList(db.X_Countries.Where(c => c.IsActive), "CountryId", "NameFa");
            ViewBag.FK_ProvinceId = new SelectList(Enumerable.Empty<SelectListItem>());
            ViewBag.FK_CityId = new SelectList(Enumerable.Empty<SelectListItem>());
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(X_StoreSetting model)
        {
            if (ModelState.IsValid)
            {
                var db = new DataClassesDatabaseDataContext();
                model.CreatedAt = DateTime.Now;
                model.IsActive = true;
                db.X_StoreSettings.InsertOnSubmit(model);
                db.SubmitChanges();
                return RedirectToAction("Index");
            }

            var db2 = new DataClassesDatabaseDataContext();
            ViewBag.FK_CountryId = new SelectList(db2.X_Countries.Where(c => c.IsActive), "CountryId", "NameFa", model.FK_CountryId);
            ViewBag.FK_ProvinceId = new SelectList(db2.X_Provinces.Where(p => p.FK_CountryId == model.FK_CountryId && p.IsActive), "ProvinceId", "NameFa", model.FK_ProvinceId);
            ViewBag.FK_CityId = new SelectList(db2.X_Cities.Where(c => c.FK_ProvinceId == model.FK_ProvinceId && c.IsActive), "CityId", "NameFa", model.FK_CityId);
            return View(model);
        }

        // اکشن‌های AJAX برای آبشاری
        public JsonResult GetProvinces(int countryId)
        {
            var db = new DataClassesDatabaseDataContext();
            var provinces = db.X_Provinces
                .Where(p => p.FK_CountryId == countryId && p.IsActive)
                .Select(p => new { Id = p.ProvinceId, Name = p.NameFa })
                .ToList();
            return Json(provinces, JsonRequestBehavior.AllowGet);
        }

        public JsonResult GetCities(int provinceId)
        {
            var db = new DataClassesDatabaseDataContext();
            var cities = db.X_Cities
                .Where(c => c.FK_ProvinceId == provinceId && c.IsActive)
                .Select(c => new { Id = c.CityId, Name = c.NameFa })
                .ToList();
            return Json(cities, JsonRequestBehavior.AllowGet);
        }

        #endregion

        #region Delete

        public ActionResult Delete(int id)
        {
            var db = new DataClassesDatabaseDataContext();
            var item = db.X_StoreSettings.FirstOrDefault(x => x.StoreSettingId == id);
            if (item == null) return HttpNotFound();
            return View(item);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            var db = new DataClassesDatabaseDataContext();
            var item = db.X_StoreSettings.FirstOrDefault(x => x.StoreSettingId == id);
            if (item == null) return HttpNotFound();

            db.X_StoreSettings.DeleteOnSubmit(item);
            db.SubmitChanges();
            return RedirectToAction("Index");
        }

        #endregion

        #region Edit

        public ActionResult Edit(int id)
        {
            var db = new DataClassesDatabaseDataContext();
            var item = db.X_StoreSettings.FirstOrDefault(x => x.StoreSettingId == id);
            if (item == null) return HttpNotFound();

            ViewBag.FK_CountryId = new SelectList(
                db.X_Countries.Where(c => c.IsActive).ToList(),
                "CountryId", "NameFa",
                item.FK_CountryId);

            ViewBag.FK_ProvinceId = new SelectList(
                db.X_Provinces.Where(p => p.FK_CountryId == item.FK_CountryId && p.IsActive).ToList(),
                "ProvinceId", "NameFa",
                item.FK_ProvinceId);

            ViewBag.FK_CityId = new SelectList(
                db.X_Cities.Where(c => c.FK_ProvinceId == item.FK_ProvinceId && c.IsActive).ToList(),
                "CityId", "NameFa",
                item.FK_CityId);

            return View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(X_StoreSetting model)
        {
            if (ModelState.IsValid)
            {
                var db = new DataClassesDatabaseDataContext();
                var item = db.X_StoreSettings.FirstOrDefault(x => x.StoreSettingId == model.StoreSettingId);
                if (item == null) return HttpNotFound();

                item.Code = model.Code;
                item.StoreNameFa = model.StoreNameFa;
                item.StoreNameEn = model.StoreNameEn;
                item.LegalName = model.LegalName;
                item.RegistrationNumber = model.RegistrationNumber;
                item.NationalId = model.NationalId;
                item.EconomicCode = model.EconomicCode;
                item.PhoneNumber = model.PhoneNumber;
                item.MobileNumber = model.MobileNumber;
                item.FaxNumber = model.FaxNumber;
                item.Email = model.Email;
                item.Website = model.Website;
                item.Help = model.Help;
                item.Copyright = model.Copyright;
                item.Security = model.Security;
                item.Services = model.Services;
                item.Information = model.Information;
                item.AbouteUs = model.AbouteUs;
                item.FK_CountryId = model.FK_CountryId;
                item.FK_ProvinceId = model.FK_ProvinceId;
                item.FK_CityId = model.FK_CityId;
                item.Address = model.Address;
                item.PostalCode = model.PostalCode;
                item.Latitude = model.Latitude;
                item.Longitude = model.Longitude;
                item.LogoUrl = model.LogoUrl;
                item.FaviconUrl = model.FaviconUrl;
                item.Description = model.Description;
                item.InstagramUrl = model.InstagramUrl;
                item.TwitterUrl = model.TwitterUrl;
                item.FacebookUrl = model.FacebookUrl;
                item.TelegramUrl = model.TelegramUrl;
                item.WhatsAppNumber = model.WhatsAppNumber;
                item.LinkedInUrl = model.LinkedInUrl;
                item.WorkingHours = model.WorkingHours;
                item.SupportPhone = model.SupportPhone;
                item.SupportEmail = model.SupportEmail;
                item.IsActive = model.IsActive;
                item.UpdatedAt = DateTime.Now;

                db.SubmitChanges();
                return RedirectToAction("Index");
            }

            var db2 = new DataClassesDatabaseDataContext();
            ViewBag.FK_CountryId = new SelectList(db2.X_Countries.Where(c => c.IsActive).ToList(), "CountryId", "NameFa", model.FK_CountryId);
            ViewBag.FK_ProvinceId = new SelectList(db2.X_Provinces.Where(p => p.FK_CountryId == model.FK_CountryId && p.IsActive).ToList(), "ProvinceId", "NameFa", model.FK_ProvinceId);
            ViewBag.FK_CityId = new SelectList(db2.X_Cities.Where(c => c.FK_ProvinceId == model.FK_ProvinceId && c.IsActive).ToList(), "CityId", "NameFa", model.FK_CityId);

            return View(model);
        }

        #endregion

        #region Store Members Management

        public ActionResult MembersIndex()
        {
            var db = new DataClassesDatabaseDataContext();

            var model = db.X_StoreSettings
                .Where(s => s.IsActive)
                .Select(s => new StoreMembersSummaryViewModel
                {
                    StoreSettingId = s.StoreSettingId,
                    StoreNameFa = s.StoreNameFa,
                    StoreNameEn = s.StoreNameEn,
                    LogoUrl = s.LogoUrl,
                    IsActive = s.IsActive,
                    CreatedAt = s.CreatedAt,
                    MembersCount = db.X_UserStoreSettings
                        .Count(us => us.FK_StoreSettingId == s.StoreSettingId && us.IsActive)
                })
                .OrderByDescending(s => s.MembersCount)
                .ToList();

            return View(model);
        }

        public ActionResult StoreMembers(int id, string q = "")
        {
            var db = new DataClassesDatabaseDataContext();
            var store = db.X_StoreSettings.FirstOrDefault(s => s.StoreSettingId == id);
            if (store == null) return HttpNotFound();

            var query = db.X_UserStoreSettings
                .Where(us => us.FK_StoreSettingId == id && us.IsActive);

            if (!string.IsNullOrWhiteSpace(q))
            {
                q = q.Trim();
                query = query.Where(us =>
                    us.X_User.UserName.Contains(q) ||
                    us.X_User.Email.Contains(q) ||
                    us.X_User.MobileNumber.Contains(q) ||
                    us.X_User.FirstName.Contains(q) ||
                    us.X_User.LastName.Contains(q));
            }

            var members = query
                .OrderByDescending(us => us.JoinedAt)
                .Select(us => new StoreMemberViewModel
                {
                    UserStoreSettingId = us.UserStoreSettingId,
                    UserId = us.FK_UserId,
                    UserName = us.X_User.UserName,
                    FullName = (us.X_User.FirstName ?? "") + " " + (us.X_User.LastName ?? ""),
                    Email = us.X_User.Email,
                    MobileNumber = us.X_User.MobileNumber,
                    ProfileImageUrl = us.X_User.ProfileImageUrl,
                    RoleInStore = us.RoleInStore,
                    IsPrimary = us.IsPrimary,
                    JoinedAt = us.JoinedAt,
                    IsUserActive = us.X_User.IsActive
                })
                .ToList();

            ViewBag.StoreSettingId = id;
            ViewBag.StoreNameFa = store.StoreNameFa;
            ViewBag.StoreLogoUrl = store.LogoUrl;
            ViewBag.SearchQuery = q;

            return View(members);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult RemoveMember(int id)
        {
            var db = new DataClassesDatabaseDataContext();
            var membership = db.X_UserStoreSettings.FirstOrDefault(us => us.UserStoreSettingId == id);
            if (membership == null)
                return Json(new { success = false, message = "عضویت یافت نشد." });

            membership.IsActive = false;
            membership.LeftAt = DateTime.Now;
            db.SubmitChanges();

            return Json(new { success = true, message = "کاربر با موفقیت از فروشگاه خارج شد." });
        }

        public ActionResult AddMembers(int id, string q = "")
        {
            var db = new DataClassesDatabaseDataContext();
            var store = db.X_StoreSettings.FirstOrDefault(s => s.StoreSettingId == id);
            if (store == null) return HttpNotFound();

            var existingUserIds = db.X_UserStoreSettings
                .Where(us => us.FK_StoreSettingId == id && us.IsActive)
                .Select(us => us.FK_UserId)
                .ToList();

            var query = db.X_Users
                .Where(u => u.IsActive && !existingUserIds.Contains(u.UserId));

            if (!string.IsNullOrWhiteSpace(q))
            {
                q = q.Trim();
                query = query.Where(u =>
                    u.UserName.Contains(q) ||
                    u.Email.Contains(q) ||
                    u.MobileNumber.Contains(q) ||
                    u.FirstName.Contains(q) ||
                    u.LastName.Contains(q));
            }

            var candidates = query
                .OrderBy(u => u.UserName)
                .Take(100)
                .Select(u => new UserCandidateViewModel
                {
                    UserId = u.UserId,
                    UserName = u.UserName,
                    FullName = (u.FirstName ?? "") + " " + (u.LastName ?? ""),
                    Email = u.Email,
                    MobileNumber = u.MobileNumber,
                    ProfileImageUrl = u.ProfileImageUrl
                })
                .ToList();

            ViewBag.StoreSettingId = id;
            ViewBag.StoreNameFa = store.StoreNameFa;
            ViewBag.SearchQuery = q;

            return View(candidates);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddMembers(int id, int[] userIds, string roleInStore = "Member", bool isPrimary = false)
        {
            var db = new DataClassesDatabaseDataContext();
            var store = db.X_StoreSettings.FirstOrDefault(s => s.StoreSettingId == id);
            if (store == null) return HttpNotFound();

            if (userIds == null || userIds.Length == 0)
            {
                TempData["Error"] = "هیچ کاربری انتخاب نشد.";
                return RedirectToAction("AddMembers", new { id });
            }

            var existingUserIds = db.X_UserStoreSettings
                .Where(us => us.FK_StoreSettingId == id && us.IsActive)
                .Select(us => us.FK_UserId)
                .ToList();

            int added = 0;
            foreach (var uid in userIds.Distinct())
            {
                if (existingUserIds.Contains(uid)) continue;

                db.X_UserStoreSettings.InsertOnSubmit(new X_UserStoreSetting
                {
                    FK_UserId = uid,
                    FK_StoreSettingId = id,
                    RoleInStore = roleInStore,
                    IsPrimary = isPrimary,
                    IsActive = true,
                    JoinedAt = DateTime.Now
                });
                added++;
            }
            db.SubmitChanges();

            TempData["Success"] = $"{added} کاربر به فروشگاه اضافه شد.";
            return RedirectToAction("StoreMembers", new { id });
        }

        #endregion
    }
}