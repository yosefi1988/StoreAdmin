using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace WebApplicationStoreAdmin.Models.ViewModel
{
        public class StoreMembersSummaryViewModel
        {
            public int StoreSettingId { get; set; }
            public string StoreNameFa { get; set; }
            public string StoreNameEn { get; set; }
            public string LogoUrl { get; set; }
            public bool IsActive { get; set; }
            public DateTime? CreatedAt { get; set; }
            public int MembersCount { get; set; }
        }

        public class StoreMemberViewModel
        {
            public int UserStoreSettingId { get; set; }
            public int UserId { get; set; }
            public string UserName { get; set; }
            public string FullName { get; set; }
            public string Email { get; set; }
            public string MobileNumber { get; set; }
            public string ProfileImageUrl { get; set; }
            public string RoleInStore { get; set; }
            public bool IsPrimary { get; set; }
            public DateTime? JoinedAt { get; set; }
            public bool IsUserActive { get; set; }
        }

        public class UserCandidateViewModel
        {
            public int UserId { get; set; }
            public string UserName { get; set; }
            public string FullName { get; set; }
            public string Email { get; set; }
            public string MobileNumber { get; set; }
            public string ProfileImageUrl { get; set; }
        }
    
}