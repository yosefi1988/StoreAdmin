using System.ComponentModel.DataAnnotations;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace WebApplicationStoreAdmin.Models.ViewModel
{
    public class ContactMessageViewModel
    {
        public int ContactMessageId { get; set; }

        [Display(Name = "نام کامل")]
        [StringLength(600)]
        public string FullName { get; set; }

        [Display(Name = "ایمیل")]
        [StringLength(150)]
        [EmailAddress(ErrorMessage = "ایمیل معتبر نیست")]
        public string Email { get; set; }

        [Display(Name = "شماره تماس")]
        [StringLength(20)]
        public string PhoneNumber { get; set; }

        [Display(Name = "متن پیام")]
        [StringLength(8000)]
        public string Message { get; set; }

        [Display(Name = "خوانده شده")]
        public bool IsRead { get; set; }

        [Display(Name = "فعال")]
        public bool IsActive { get; set; }

        [Display(Name = "تاریخ ایجاد")]
        public DateTime CreatedAt { get; set; }

        [Display(Name = "نوع پیام")]
        [StringLength(30)]
        public string MessageType { get; set; }

        [Display(Name = "موضوع")]
        [StringLength(800)]
        public string Subject { get; set; }

        [Display(Name = "تصویر ۱")]
        [StringLength(2000)]
        public string ImageUrl1 { get; set; }

        [Display(Name = "تصویر ۲")]
        [StringLength(2000)]
        public string ImageUrl2 { get; set; }
    }
}