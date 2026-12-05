using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using WebApplicationStoreAdmin.Models;

namespace WebApplicationStoreAdmin.Controllers
{
    public class HomeController : Controller
    {
        //private officia1_StoreEntities db = new officia1_StoreEntities();

        public ActionResult Index()
        {
            var db = new DataClassesDatabaseDataContext();

            // Total Users = تعداد کل کاربران فعال
            ViewBag.UserCount = db.X_Users.Count(u => u.IsActive);

            // تعداد اعضای جدیدی که دیروز عضو فروشگاه‌ها شدن
            var yesterdayStart = DateTime.Today.AddDays(-1);
            var yesterdayEnd = DateTime.Today;

            ViewBag.NewMembersYesterday = db.X_UserStoreSettings
                .Count(us => us.IsActive
                          && us.JoinedAt >= yesterdayStart
                          && us.JoinedAt < yesterdayEnd);

            // بقیه آمارها (فعلاً نمونه)
            ViewBag.TransactionCountInLastSevenenDay = 200;
            ViewBag.TransactionCount = 300;
            ViewBag.TransactionAmountInLastSevenenDay = 400;
            ViewBag.TransactionAmount = 500;
            ViewBag.RemainingObjectCount = 600;
            ViewBag.AllBuyObjectCount = 700;

            return View();
        }


        public ActionResult Index2()
        {
            return View();
        }

        public ActionResult indexLinks()
        {
            return View();
        }
        public ActionResult IndexUsers()
        {
            //User Count
            ViewBag.UserCount = getUserCount();
            ViewBag.ASPUserCount = getASPUserCount();


            return View();
        }

        private dynamic getUserCount()
        {
            //return db.SD_Users.Count();
            return 52;
        }
        private dynamic getASPUserCount()
        {
            //return db.AspNetUsers.Count();
            return 100;
        }

        
        public ActionResult About()
        {
            ViewBag.Message = "Your application description page.";

            return View();
        }

        public ActionResult Contact()
        {
            ViewBag.Message = "Your contact page.";

            return View();
        }
    }
}