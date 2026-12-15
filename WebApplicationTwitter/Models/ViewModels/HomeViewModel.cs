using System;
using System.Collections.Generic;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using WebApplicationTwitter.Models;
using WebApplicationTwitter.Models.ViewModels.Wizard;
using System;
using System.Collections.Generic;
using WebApplicationTwitter.Models;

namespace WebApplicationTwitter.Models
{
    public class HomeViewModel
    {
        public StoreSettingVM Settings { get; set; }
        public List<CarItemVM> LatestCars { get; set; }
        public List<List<X_ContactMessage>> CommentsGrouped { get; set; }

        public List<StoreSettingVM> Partners { get; set; }

    }

    public class StoreSettingVM
    {
        public string StoreNameFa { get; set; }
        public string StoreNameEn { get; set; }
        public string LogoUrl { get; set; }
        public string PhoneNumber { get; set; }
        public string MobileNumber { get; set; }
        public string FaxNumber { get; set; }
        public string Email { get; set; }
        public string Address { get; set; }
        public string WorkingHours { get; set; }
        public string Description { get; set; }     // ← اضافه شد
        public string AbouteUs { get; set; }         // ← اضافه شد
        public string FacebookUrl { get; set; }
        public string TwitterUrl { get; set; }
        public string InstagramUrl { get; set; }
        public string LinkedInUrl { get; set; }
        public int StoreSettingId { get; internal set; }
    }

    public class CarItemVM
    {
        public int ProductId { get; set; }
        public string NameFa { get; set; }
        public string ImageUrl { get; set; }
        public decimal? Price { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}