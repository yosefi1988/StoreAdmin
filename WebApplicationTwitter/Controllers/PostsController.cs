using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using WebApplicationTwitter.Models;
using WebApplicationTwitter.Services;

namespace WebApplicationTwitter.Controllers
{
    [AllowAnonymous]
    public class PostsController : BaseController
    {
        private const int DefaultPageSize = 10;
        private const int MaxPageSize = 30;
        private const int DefaultCommentsPageSize = 20;

        // ============================================================
        // Helper: ساخت آدرس لاگین با returnUrl
        // ============================================================
        private string BuildLoginUrl(string returnUrl)
        {
            if (string.IsNullOrEmpty(returnUrl) || !Url.IsLocalUrl(returnUrl))
                returnUrl = Url.Action("Feed", "Posts");

            return Url.Action("Index", "Login", new { returnUrl = returnUrl });
        }

        // ============================================================
        // Helper: پاسخ استانداردِ «نیاز به لاگین»
        // ============================================================
        private JsonResult NeedLoginResult(string defaultReturnUrl = null)
        {
            string returnUrl = defaultReturnUrl;

            if (string.IsNullOrEmpty(returnUrl) && Request.UrlReferrer != null)
                returnUrl = Request.UrlReferrer.PathAndQuery;

            if (string.IsNullOrEmpty(returnUrl))
                returnUrl = Url.Action("Feed", "Posts");

            return Json(new
            {
                success = false,
                requireLogin = true,
                loginUrl = BuildLoginUrl(returnUrl),
                message = "برای این عملیات باید وارد شوید."
            });
        }

        // ============================================================
        // Helper: گرفتن UserId از cookie auth_token
        // ============================================================
        public int? GetCurrentUserId()
        {
            if (HttpContext != null && HttpContext.Items != null
                && HttpContext.Items["UserId"] != null)
            {
                object item = HttpContext.Items["UserId"];
                if (item is int) return (int)item;
            }

            if (Request != null && Request.Cookies != null
                && Request.Cookies["auth_token"] != null)
            {
                string authToken = Request.Cookies["auth_token"].Value;
                if (!string.IsNullOrEmpty(authToken))
                {
                    try
                    {
                        var tokenService = new SessionTokenService();
                        var currentUser = tokenService.ValidateToken(authToken);
                        if (currentUser != null) return currentUser.UserId;
                    }
                    catch { /* ignore */ }
                }
            }

            return null;
        }

        // ============================================================
        // Helper: گرفتن سازمان یا صنف فعال
        // ============================================================
        // ============================================================
        // Helper: گرفتن سازمان یا صنف فعال (با اعتبارسنجی عضویت)
        // ============================================================
        private int? GetCurrentStoreId()
        {
            int? candidate = null;

            // 1) Session (اگر مقدار معتبر int دارد) 

            if (Session != null && Session["ActiveStoreSettingId"] is int)
                candidate = (int)Session["ActiveStoreSettingId"];

            // 2) DB fallback: اگر سشن مقدار نداشت، از کاربر بخوان
            if (!candidate.HasValue)
            {
                var uid = GetCurrentUserId();
                if (uid.HasValue)
                {
                    try
                    {
                        using (var db = new DataClassesDatabaseDataContextDataContext())
                        {
                            var user = db.X_Users.FirstOrDefault(u => u.UserId == uid.Value);
                            if (user != null && user.FK_ActiveStoreSettingId.HasValue)
                                candidate = user.FK_ActiveStoreSettingId.Value;
                        }
                    }
                    catch { /* ignore */ }
                }
            }

            if (!candidate.HasValue) return null;

            // 3) اعتبارسنجی عضویت: کاربر باید در این سازمان یا صنف عضو فعال باشد
            var userId = GetCurrentUserId();
            if (userId.HasValue)
            {
                try
                {
                    using (var db = new DataClassesDatabaseDataContextDataContext())
                    {
                        bool stillMember = db.X_UserStoreSettings.Any(us =>
                            us.FK_UserId == userId.Value &&
                            us.FK_StoreSettingId == candidate.Value &&
                            us.IsActive &&
                            us.LeftAt == null);

                        // اگر عضو نیست، سشن را پاک کن و null برگردان
                        if (!stillMember)
                        {
                            if (Session != null) Session["ActiveStoreSettingId"] = null;
                            return null;
                        }
                    }
                }
                catch { /* ignore */ }
            }

            // 4) کش در سشن برای درخواست‌های بعدی
            if (Session != null) Session["ActiveStoreSettingId"] = candidate.Value;

            return candidate.Value;
        }
        // ============================================================
        // صفحه فید
        // ============================================================
        public ActionResult Feed()
        {
            ViewBag.IsLoggedIn = GetCurrentUserId().HasValue;
            return View();
        }

        // ============================================================
        // AJAX: فید پیوسته (فیلتر بر اساس سازمان یا صنف فعال)
        // ============================================================
        [HttpGet]
        public JsonResult GetFeed(int skip = 0, int take = DefaultPageSize, string search = null, string sort = null)
        {
            if (take < 1) take = DefaultPageSize;
            if (take > MaxPageSize) take = MaxPageSize;
            if (skip < 0) skip = 0;

            try
            {
                var currentUserId = GetCurrentUserId();
                var currentStoreId = GetCurrentStoreId();

                if (!currentStoreId.HasValue)
                {
                    return Json(new
                    {
                        success = false,
                        requireLogin = true,
                        message = "برای مشاهده فید، لطفاً وارد شوید.",
                        Data = new object[0],
                        Total = 0,
                        HasMore = false,
                        Skip = skip
                    }, JsonRequestBehavior.AllowGet);
                }

                int userIdValue = currentUserId.HasValue ? currentUserId.Value : -1;
                int storeIdValue = currentStoreId.Value;

                using (var db = new DataClassesDatabaseDataContextDataContext())
                {
                    var baseQuery = from r in db.X_Resources
                                    join u in db.X_Users on r.FK_UserId equals u.UserId
                                    where r.IsActive
                                       && r.FK_StoreSettingId == storeIdValue
                                    select new
                                    {
                                        ResourceId = r.ResourceId,
                                        Title = r.NameFa,
                                        Content = r.Description,
                                        CreatedAt = r.CreatedAt,
                                        AuthorId = u.UserId,
                                        AuthorName = u.UserName,
                                        AuthorFirstName = u.FirstName,
                                        AuthorLastName = u.LastName,
                                        AuthorProfileImage = u.ProfileImageUrl,

                                        ImageUrl = db.X_ResourceImages
                                            .Where(i => i.FK_ResourceId == r.ResourceId
                                                     && i.IsActive
                                                     && i.IsMain == true)
                                            .Select(i => i.ImageUrl)
                                            .FirstOrDefault(),

                                        LikeCount = db.X_ResourceLikes
                                            .Count(l => l.FK_ResourceId == r.ResourceId),

                                        CommentCount = db.X_Reviews
                                            .Count(c => c.FK_ResourceId == r.ResourceId
                                                     && c.IsActive
                                                     && c.IsApproved),

                                        IsLikedByMe = currentUserId.HasValue &&
                                            db.X_ResourceLikes.Any(l =>
                                                l.FK_ResourceId == r.ResourceId &&
                                                l.FK_UserId == userIdValue)
                                    };

                    // ==== اعمال جستجو ====
                    if (!string.IsNullOrWhiteSpace(search))
                    {
                        search = search.Trim();
                        baseQuery = baseQuery.Where(p =>
                            p.Title.Contains(search) ||
                            p.Content.Contains(search) ||
                            p.AuthorName.Contains(search) ||
                            p.AuthorFirstName.Contains(search) ||
                            p.AuthorLastName.Contains(search));
                    }

                    // ==== اعمال مرتب‌سازی ====
                    if (sort == "likes")
                    {
                        baseQuery = baseQuery.OrderByDescending(p => p.LikeCount)
                                             .ThenByDescending(p => p.CreatedAt);
                    }
                    else
                    {
                        baseQuery = baseQuery.OrderByDescending(p => p.CreatedAt);
                    }

                    var total = baseQuery.Count();

                    // دیتای خام را از دیتابیس می‌گیریم
                    var rawData = baseQuery.Skip(skip).Take(take).ToList();

                    // 🔴 کوتاه کردن متن سمت سرور (حداکثر ۳۰۰ کاراکتر)
                    var data = rawData.Select(p => new
                    {
                        p.ResourceId,
                        p.Title,
                        Content = !string.IsNullOrEmpty(p.Content) && p.Content.Length > 300
                                  ? p.Content.Substring(0, 300) + "..."
                                  : p.Content,
                        p.CreatedAt,
                        p.AuthorId,
                        p.AuthorName,
                        p.AuthorFirstName,
                        p.AuthorLastName,
                        p.AuthorProfileImage,
                        p.ImageUrl,
                        p.LikeCount,
                        p.CommentCount,
                        p.IsLikedByMe
                    }).ToList();

                    return Json(new
                    {
                        success = true,
                        Data = data,
                        Total = total,
                        HasMore = (skip + take) < total,
                        Skip = skip + take,
                        CurrentUserId = currentUserId,
                        CurrentStoreId = currentStoreId
                    }, JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "خطا در بارگذاری فید: " + ex.Message,
                    detail = ex.ToString(),
                    Data = new object[0],
                    Total = 0,
                    HasMore = false,
                    Skip = skip
                }, JsonRequestBehavior.AllowGet);
            }
        }
        // ============================================================
        // AJAX: جزئیات یک پست (فقط از همان سازمان یا صنف)
        // ============================================================
        [HttpGet]
        public JsonResult GetPost(int resourceId)
        {
            try
            {
                var currentUserId = GetCurrentUserId();
                var currentStoreId = GetCurrentStoreId();
                int userIdValue = currentUserId.HasValue ? currentUserId.Value : -1;

                using (var db = new DataClassesDatabaseDataContextDataContext())
                {
                    var post = (from r in db.X_Resources
                                join u in db.X_Users on r.FK_UserId equals u.UserId
                                where r.ResourceId == resourceId
                                   && r.IsActive
                                   && (!currentStoreId.HasValue || r.FK_StoreSettingId == currentStoreId.Value)
                                select new
                                {
                                    ResourceId = r.ResourceId,
                                    Title = r.NameFa,
                                    Content = r.Description,
                                    CreatedAt = r.CreatedAt,
                                    AuthorId = u.UserId,
                                    AuthorName = u.UserName,
                                    AuthorFirstName = u.FirstName,
                                    AuthorLastName = u.LastName,
                                    AuthorProfileImage = u.ProfileImageUrl,
                                    ImageUrl = db.X_ResourceImages
                                        .Where(i => i.FK_ResourceId == r.ResourceId
                                                 && i.IsActive && i.IsMain)
                                        .Select(i => i.ImageUrl).FirstOrDefault(),
                                    LikeCount = db.X_ResourceLikes
                                        .Count(l => l.FK_ResourceId == r.ResourceId),
                                    CommentCount = db.X_Reviews
                                        .Count(c => c.FK_ResourceId == r.ResourceId
                                                 && c.IsActive && c.IsApproved),
                                    IsLikedByMe = currentUserId.HasValue &&
                                        db.X_ResourceLikes.Any(l =>
                                            l.FK_ResourceId == r.ResourceId &&
                                            l.FK_UserId == userIdValue)
                                }).FirstOrDefault();

                    if (post == null)
                        return Json(new { success = false, message = "پست یافت نشد یا دسترسی ندارید." },
                                    JsonRequestBehavior.AllowGet);

                    return Json(new { success = true, post = post },
                                JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message, detail = ex.StackTrace },
                            JsonRequestBehavior.AllowGet);
            }
        }

        // ============================================================
        // POST: ایجاد پست جدید (با سازمان یا صنف فعال)
        // ============================================================
        [HttpPost]
        public JsonResult Create(string title, string content, string imageUrls = null)
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
                return NeedLoginResult();

            var storeId = GetCurrentStoreId();
            if (!storeId.HasValue)
                return Json(new { success = false, message = "سازمان یا صنف فعال تعیین نشده. لطفاً دوباره لاگین کنید." });

            //if (string.IsNullOrWhiteSpace(title))
            //    return Json(new { success = false, message = "عنوان الزامی است." });

            if (string.IsNullOrWhiteSpace(content))
                return Json(new { success = false, message = "متن الزامی است." });

            title = title.Trim();
            content = content.Trim();

            if (title.Length > 400)
                return Json(new { success = false, message = "عنوان حداکثر ۴۰۰ کاراکتر." });

            if (content.Length > 2000)
                return Json(new { success = false, message = "متن حداکثر ۲۰۰۰ کاراکتر." });

            var urlList = new List<string>();
            if (!string.IsNullOrWhiteSpace(imageUrls))
            {
                urlList = imageUrls
                    .Split(new[] { ',', '|' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(u => u.Trim())
                    .Where(u => !string.IsNullOrEmpty(u))
                    .Take(10)
                    .ToList();
            }

            try
            {
                using (var db = new DataClassesDatabaseDataContextDataContext())
                {
                    var resource = new X_Resource
                    {
                        NameFa = title,
                        Description = content,
                        FK_UserId = userId.Value,
                        FK_StoreSettingId = storeId.Value,   // ← سازمان یا صنف فعال
                        IsActive = true,
                        CreatedAt = DateTime.Now
                    };
                    db.X_Resources.InsertOnSubmit(resource);
                    db.SubmitChanges();

                    string mainImageUrl = null;
                    if (urlList.Count > 0)
                    {
                        mainImageUrl = urlList[0];

                        for (int i = 0; i < urlList.Count; i++)
                        {
                            db.X_ResourceImages.InsertOnSubmit(new X_ResourceImage
                            {
                                FK_ResourceId = resource.ResourceId,
                                ImageUrl = urlList[i],
                                IsMain = (i == 0),
                                SortOrder = i + 1,
                                IsActive = true,
                                CreatedAt = DateTime.Now
                            });
                        }
                        db.SubmitChanges();
                    }

                    var user = db.X_Users.First(u => u.UserId == userId.Value);

                    return Json(new
                    {
                        success = true,
                        message = "پست ارسال شد.",
                        post = new
                        {
                            ResourceId = resource.ResourceId,
                            Title = resource.NameFa,
                            Content = resource.Description,
                            CreatedAt = resource.CreatedAt,
                            AuthorId = user.UserId,
                            AuthorName = user.UserName,
                            AuthorFirstName = user.FirstName,
                            AuthorLastName = user.LastName,
                            AuthorProfileImage = user.ProfileImageUrl,
                            ImageUrl = mainImageUrl,
                            ImageUrls = urlList,
                            LikeCount = 0,
                            CommentCount = 0,
                            IsLikedByMe = false
                        }
                    });
                }
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "خطا: " + ex.Message,
                    detail = ex.StackTrace
                });
            }
        }

        // ============================================================
        // POST: حذف پست (با چک سازمان یا صنف)
        // ============================================================
        [HttpPost]
        public JsonResult Delete(int resourceId)
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
                return NeedLoginResult();

            try
            {
                using (var db = new DataClassesDatabaseDataContextDataContext())
                {
                    var resource = db.X_Resources
                        .FirstOrDefault(r => r.ResourceId == resourceId);
                    if (resource == null)
                        return Json(new { success = false, message = "پست یافت نشد." });

                    if (resource.FK_UserId != userId.Value)
                        return Json(new { success = false, message = "دسترسی ندارید." });

                    // چک سازمان یا صنف فعال (اختیاری ولی توصیه‌شده)
                    var storeId = GetCurrentStoreId();
                    if (storeId.HasValue && resource.FK_StoreSettingId != storeId.Value)
                        return Json(new { success = false, message = "این پست متعلق به سازمان یا صنف دیگری است." });

                    resource.IsActive = false;
                    db.SubmitChanges();

                    return Json(new { success = true, message = "پست حذف شد." });
                }
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = ex.Message,
                    detail = ex.StackTrace
                });
            }
        }

        // ============================================================
        // POST: لایک / آنلایک
        // ============================================================
        [HttpPost]
        public JsonResult ToggleLike(int resourceId)
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
                return NeedLoginResult();

            try
            {
                using (var db = new DataClassesDatabaseDataContextDataContext())
                {
                    var resource = db.X_Resources
                        .FirstOrDefault(r => r.ResourceId == resourceId && r.IsActive);
                    if (resource == null)
                        return Json(new { success = false, message = "پست یافت نشد." });

                    var existing = db.X_ResourceLikes
                        .FirstOrDefault(l => l.FK_ResourceId == resourceId
                                          && l.FK_UserId == userId.Value);

                    bool isLiked;
                    if (existing != null)
                    {
                        db.X_ResourceLikes.DeleteOnSubmit(existing);
                        isLiked = false;
                    }
                    else
                    {
                        db.X_ResourceLikes.InsertOnSubmit(new X_ResourceLike
                        {
                            FK_ResourceId = resourceId,
                            FK_UserId = userId.Value,
                            CreatedAt = DateTime.Now
                        });
                        isLiked = true;
                    }
                    db.SubmitChanges();

                    var likeCount = db.X_ResourceLikes
                        .Count(l => l.FK_ResourceId == resourceId);

                    return Json(new
                    {
                        success = true,
                        isLiked = isLiked,
                        likeCount = likeCount
                    });
                }
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = ex.Message,
                    detail = ex.StackTrace
                });
            }
        }

        // ============================================================
        // AJAX: کامنت‌های یک پست
        // ============================================================
        [HttpGet]
        public JsonResult GetComments(int resourceId, int skip = 0, int take = DefaultCommentsPageSize)
        {
            if (take < 1) take = DefaultCommentsPageSize;
            if (take > 50) take = 50;
            if (skip < 0) skip = 0;

            try
            {
                using (var db = new DataClassesDatabaseDataContextDataContext())
                {
                    var query = from c in db.X_Reviews
                                join u in db.X_Users on c.FK_UserId equals u.UserId
                                where c.FK_ResourceId == resourceId
                                   && c.IsActive
                                   && c.IsApproved
                                orderby c.CreatedAt descending
                                select new
                                {
                                    CommentId = c.ReviewId,
                                    Comment = c.Comment,
                                    Rating = (int)c.Rating,
                                    CreatedAt = c.CreatedAt,
                                    AuthorId = u.UserId,
                                    AuthorName = u.UserName,
                                    AuthorFirstName = u.FirstName,
                                    AuthorLastName = u.LastName,
                                    AuthorProfileImage = u.ProfileImageUrl,

                                    ImageUrls = db.X_ReviewImages
                                        .Where(i => i.FK_ReviewId == c.ReviewId && i.IsActive)
                                        .OrderBy(i => i.SortOrder)
                                        .Select(i => i.ImageUrl)
                                        .ToList()
                                };

                    var total = query.Count();

                    var data = query
                        .Skip(skip)
                        .Take(take)
                        .ToList()
                        .Select(c => new
                        {
                            c.CommentId,
                            c.Comment,
                            c.Rating,
                            c.CreatedAt,
                            c.AuthorId,
                            c.AuthorName,
                            c.AuthorFirstName,
                            c.AuthorLastName,
                            c.AuthorProfileImage,
                            c.ImageUrls
                        })
                        .ToList();

                    return Json(new
                    {
                        success = true,
                        Data = data,
                        Total = total,
                        HasMore = (skip + take) < total
                    }, JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = ex.Message,
                    detail = ex.StackTrace,
                    Data = new object[0],
                    Total = 0,
                    HasMore = false
                }, JsonRequestBehavior.AllowGet);
            }
        }

        // ============================================================
        // POST: افزودن کامنت
        // ============================================================
        [HttpPost]
        public JsonResult AddComment(int resourceId, string comment, string imageUrls = null)
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
                return NeedLoginResult();

            comment = (comment ?? "").Trim();

            var urlList = new List<string>();
            if (!string.IsNullOrWhiteSpace(imageUrls))
            {
                urlList = imageUrls
                    .Split(new[] { ',', '|' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(u => u.Trim())
                    .Where(u => !string.IsNullOrEmpty(u))
                    .Take(6)
                    .ToList();
            }

            if (string.IsNullOrWhiteSpace(comment) && urlList.Count == 0)
                return Json(new { success = false, message = "متن یا تصویر کامنت را وارد کنید." });

            if (comment.Length > 4000)
                return Json(new { success = false, message = "حداکثر ۴۰۰۰ کاراکتر." });

            try
            {
                using (var db = new DataClassesDatabaseDataContextDataContext())
                {
                    var exists = db.X_Resources
                        .Any(r => r.ResourceId == resourceId && r.IsActive);
                    if (!exists)
                        return Json(new { success = false, message = "پست یافت نشد." });

                    var finalComment = string.IsNullOrWhiteSpace(comment)
                        ? "📷 تصویر"
                        : comment;

                    var review = new X_Review
                    {
                        FK_ResourceId = resourceId,
                        FK_UserId = userId.Value,
                        Comment = finalComment,
                        Rating = 5,
                        IsApproved = true,
                        IsActive = true,
                        CreatedAt = DateTime.Now
                    };
                    db.X_Reviews.InsertOnSubmit(review);
                    db.SubmitChanges();

                    for (int i = 0; i < urlList.Count; i++)
                    {
                        db.X_ReviewImages.InsertOnSubmit(new X_ReviewImage
                        {
                            FK_ReviewId = review.ReviewId,
                            ImageUrl = urlList[i],
                            SortOrder = i + 1,
                            IsActive = true,
                            CreatedAt = DateTime.Now
                        });
                    }
                    db.SubmitChanges();

                    var user = db.X_Users.First(u => u.UserId == userId.Value);

                    var newCommentCount = db.X_Reviews
                        .Count(c => c.FK_ResourceId == resourceId
                                 && c.IsActive && c.IsApproved);

                    return Json(new
                    {
                        success = true,
                        message = "کامنت ثبت شد.",
                        comment = new
                        {
                            CommentId = review.ReviewId,
                            Comment = review.Comment,
                            CreatedAt = review.CreatedAt,
                            AuthorId = user.UserId,
                            AuthorName = user.UserName,
                            AuthorFirstName = user.FirstName,
                            AuthorLastName = user.LastName,
                            AuthorProfileImage = user.ProfileImageUrl,
                            ImageUrls = urlList
                        },
                        commentCount = newCommentCount
                    });
                }
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = ex.Message,
                    detail = ex.StackTrace
                });
            }
        }

        // ============================================================
        // POST: حذف کامنت
        // ============================================================
        [HttpPost]
        public JsonResult DeleteComment(int commentId)
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
                return NeedLoginResult();

            try
            {
                using (var db = new DataClassesDatabaseDataContextDataContext())
                {
                    var review = db.X_Reviews.FirstOrDefault(r => r.ReviewId == commentId);
                    if (review == null)
                        return Json(new { success = false, message = "کامنت یافت نشد." });

                    var post = db.X_Resources
                        .FirstOrDefault(r => r.ResourceId == review.FK_ResourceId);

                    if (review.FK_UserId != userId.Value &&
                        (post == null || post.FK_UserId != userId.Value))
                        return Json(new { success = false, message = "دسترسی ندارید." });

                    var images = db.X_ReviewImages
                        .Where(i => i.FK_ReviewId == review.ReviewId);
                    foreach (var img in images)
                    {
                        img.IsActive = false;
                    }

                    review.IsActive = false;
                    review.UpdatedAt = DateTime.Now;
                    db.SubmitChanges();

                    var commentCount = db.X_Reviews
                        .Count(c => c.FK_ResourceId == review.FK_ResourceId
                                 && c.IsActive && c.IsApproved);

                    return Json(new
                    {
                        success = true,
                        message = "کامنت حذف شد.",
                        commentCount = commentCount
                    });
                }
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = ex.Message,
                    detail = ex.StackTrace
                });
            }
        }

        // ============================================================
        // POST: آپلود چند تصویر برای پست
        // ============================================================
        [HttpPost]
        public JsonResult UploadImage()
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
                return NeedLoginResult();

            try
            {
                var files = Request.Files;
                if (files == null || files.Count == 0)
                    return Json(new { success = false, message = "فایلی انتخاب نشده" });

                var allowed = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
                var folder = Server.MapPath("~/Uploads/Posts/");
                if (!System.IO.Directory.Exists(folder))
                    System.IO.Directory.CreateDirectory(folder);

                var results = new List<object>();
                var errors = new List<string>();

                for (int i = 0; i < files.Count; i++)
                {
                    var file = files[i];
                    if (file == null || file.ContentLength == 0) continue;

                    var ext = System.IO.Path.GetExtension(file.FileName).ToLower();
                    if (!allowed.Contains(ext))
                    {
                        errors.Add(file.FileName + ": فرمت مجاز نیست");
                        continue;
                    }

                    if (file.ContentLength > 5 * 1024 * 1024)
                    {
                        errors.Add(file.FileName + ": حجم بیش از ۵ مگابایت");
                        continue;
                    }

                    var fileName = Guid.NewGuid().ToString("N") + ext;
                    var fullPath = System.IO.Path.Combine(folder, fileName);
                    file.SaveAs(fullPath);

                    results.Add(new
                    {
                        fileName = file.FileName,
                        url = Url.Content("~/Uploads/Posts/" + fileName)
                    });
                }

                return Json(new
                {
                    success = results.Count > 0,
                    files = results,
                    errors = errors,
                    message = results.Count > 0
                        ? results.Count + " فایل آپلود شد"
                        : "هیچ فایلی آپلود نشد"
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "خطا: " + ex.Message });
            }
        }

        // ============================================================
        // GET: صفحه جزئیات پست (با چک سازمان یا صنف)
        // ============================================================
        // ============================================================
        // GET: صفحه جزئیات پست (با چک سازمان یا صنف)
        // ============================================================
        [HttpGet]
        public ActionResult Detail(int id)
        {
            var storeId = GetCurrentStoreId();

            // خزنده‌ها کوکی/Session ندارند → storeId ممکن است null باشد
            if (!storeId.HasValue)
                storeId = 1;

            using (var db = new DataClassesDatabaseDataContextDataContext())
            {
                var post = db.X_Resources
                    .Where(r => r.ResourceId == id
                             && r.IsActive
                             && r.FK_StoreSettingId == storeId.Value)
                    .Select(r => new
                    {
                        r.ResourceId,
                        r.NameFa,
                        r.Description,
                        r.ImageUrl
                    })
                    .FirstOrDefault();

                var store = db.X_StoreSettings
                    .Where(r => r.StoreSettingId == storeId.Value)
                    .Select(r => new
                    {
                        r.LogoUrl,
                        r.AbouteUs
                    })
                    .FirstOrDefault();

                if (post == null)
                    return HttpNotFound("پست یافت نشد یا دسترسی ندارید.");

                ViewBag.ResourceId = id;

                // --- مقادیر OG (باید absolute و https باشند) ---
                var baseUrl = "https://timeline.srvd.ir";

                ViewBag.OgTitle = !string.IsNullOrWhiteSpace(post.NameFa)
                    ? post.NameFa
                    : "پست";

                ViewBag.OgDescription = !string.IsNullOrWhiteSpace(post.Description)
                    ? post.Description
                    : "";

                if (!string.IsNullOrWhiteSpace(post.ImageUrl))
                {
                    var imageUrl = post.ImageUrl.StartsWith("http")
                        ? post.ImageUrl
                        : baseUrl + "/" + post.ImageUrl.TrimStart('/');

                    if (imageUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
                        imageUrl = "https://" + imageUrl.Substring("http://".Length);

                    ViewBag.OgImage = imageUrl;
                }
                else if (store != null && !string.IsNullOrWhiteSpace(store.LogoUrl))
                {
                    var logoUrl = store.LogoUrl.StartsWith("http")
                        ? store.LogoUrl
                        : baseUrl + "/" + store.LogoUrl.TrimStart('/');

                    if (logoUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
                        logoUrl = "https://" + logoUrl.Substring("http://".Length);

                    ViewBag.OgImage = logoUrl;
                }
                else
                {
                    var baseHttps = baseUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                        ? "https://" + baseUrl.Substring("http://".Length)
                        : baseUrl;

                    ViewBag.OgImage = baseHttps + "/Content/images/logo.png";
                }

                ViewBag.OgUrl = $"{baseUrl}/Posts/Detail/{id}";

                return View();
            }
        }

        // ============================================================
        // GET: یک پست کامل (برای صفحه Detail)
        // ============================================================
        [HttpGet]
        public JsonResult GetPostFull(int resourceId)
        {
            try
            {
                var currentUserId = GetCurrentUserId();
                var currentStoreId = GetCurrentStoreId();

                if (!currentStoreId.HasValue)
                    currentStoreId = 8;

                if (!currentUserId.HasValue)
                    currentUserId = 2;

                int userIdValue = currentUserId.HasValue ? currentUserId.Value : -1;

                using (var db = new DataClassesDatabaseDataContextDataContext())
                {
                    var post = (from r in db.X_Resources
                                join u in db.X_Users on r.FK_UserId equals u.UserId
                                where r.ResourceId == resourceId
                                   && r.IsActive
                                   && (!currentStoreId.HasValue || r.FK_StoreSettingId == currentStoreId.Value)
                                select new
                                {
                                    ResourceId = r.ResourceId,
                                    Title = r.NameFa,
                                    Content = r.Description,
                                    CreatedAt = r.CreatedAt,
                                    AuthorId = u.UserId,
                                    AuthorName = u.UserName,
                                    AuthorFirstName = u.FirstName,
                                    AuthorLastName = u.LastName,
                                    AuthorProfileImage = u.ProfileImageUrl,

                                    ImageUrls = db.X_ResourceImages
                                        .Where(i => i.FK_ResourceId == r.ResourceId && i.IsActive)
                                        .OrderBy(i => i.SortOrder)
                                        .Select(i => i.ImageUrl)
                                        .ToList(),

                                    LikeCount = db.X_ResourceLikes
                                        .Count(l => l.FK_ResourceId == r.ResourceId),

                                    CommentCount = db.X_Reviews
                                        .Count(c => c.FK_ResourceId == r.ResourceId
                                                 && c.IsActive && c.IsApproved),

                                    IsLikedByMe = currentUserId.HasValue &&
                                        db.X_ResourceLikes.Any(l =>
                                            l.FK_ResourceId == r.ResourceId &&
                                            l.FK_UserId == userIdValue)
                                }).FirstOrDefault();

                    if (post == null)
                        return Json(new { success = false, message = "پست یافت نشد یا دسترسی ندارید." },
                                    JsonRequestBehavior.AllowGet);

                    // ===== محدودیت برای کاربر ۲ =====
                    if (userIdValue == 2)
                    {
                        string limitedContent = string.Empty;
                        if (!string.IsNullOrEmpty(post.Content))
                        {
                            int visibleLength = (int)Math.Ceiling(post.Content.Length * 0.10);
                            // حداقل ۱ کاراکتر
                            if (visibleLength < 1) visibleLength = 1;

                            limitedContent = post.Content.Substring(0, visibleLength) + " ..." + "برای خواندن ادامه متن باید لاگین شوید.";
                        }

                        var staticImage = Url.Content("~/Content/images/locked-post-placeholder.jpg");
                        // یا اگر آدرس کامل CDN می‌خواهید:
                        // var staticImage = "https://yourcdn.com/images/locked-post-placeholder.jpg";

                        return Json(new
                        {
                            success = true,
                            post = new
                            {
                                post.ResourceId,
                                post.Title,
                                Content = limitedContent,
                                post.CreatedAt,
                                post.AuthorId,
                                post.AuthorName,
                                post.AuthorFirstName,
                                post.AuthorLastName,
                                post.AuthorProfileImage,
                                ImageUrls = new List<string> { staticImage },
                                post.LikeCount,
                                post.CommentCount,
                                post.IsLikedByMe,
                                IsLimited = true   // فلگ اختیاری برای فرانت
                            }
                        }, JsonRequestBehavior.AllowGet);
                    }

                    return Json(new { success = true, post = post },
                                JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message },
                            JsonRequestBehavior.AllowGet);
            }
        }

        // ============================================================
        // POST: آپلود چند تصویر برای کامنت
        // ============================================================
        [HttpPost]
        public JsonResult UploadCommentImages()
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
                return NeedLoginResult();

            try
            {
                var files = Request.Files;
                if (files == null || files.Count == 0)
                    return Json(new { success = false, message = "فایلی انتخاب نشده" });

                var allowed = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
                var folder = Server.MapPath("~/Uploads/Comments/");
                if (!System.IO.Directory.Exists(folder))
                    System.IO.Directory.CreateDirectory(folder);

                var results = new List<object>();
                var errors = new List<string>();

                for (int i = 0; i < files.Count; i++)
                {
                    var file = files[i];
                    if (file == null || file.ContentLength == 0) continue;

                    var ext = System.IO.Path.GetExtension(file.FileName).ToLower();
                    if (!allowed.Contains(ext))
                    {
                        errors.Add(file.FileName + ": فرمت مجاز نیست");
                        continue;
                    }

                    if (file.ContentLength > 5 * 1024 * 1024)
                    {
                        errors.Add(file.FileName + ": حجم بیش از ۵ مگابایت");
                        continue;
                    }

                    var fileName = Guid.NewGuid().ToString("N") + ext;
                    var fullPath = System.IO.Path.Combine(folder, fileName);
                    file.SaveAs(fullPath);

                    results.Add(new
                    {
                        fileName = file.FileName,
                        url = Url.Content("~/Uploads/Comments/" + fileName)
                    });
                }

                return Json(new
                {
                    success = results.Count > 0,
                    files = results,
                    errors = errors,
                    message = results.Count > 0
                        ? results.Count + " فایل آپلود شد"
                        : "هیچ فایلی آپلود نشد"
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "خطا: " + ex.Message });
            }
        }

        // ============================================================
        // GET: لیست سازمان یا صنف‌های کاربر جاری
        // ============================================================
        [HttpGet]
        public JsonResult GetMyStores()
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
                return NeedLoginResult();

            try
            {
                using (var db = new DataClassesDatabaseDataContextDataContext())
                {
                    var activeStoreId = GetCurrentStoreId();

                    var stores = (from us in db.X_UserStoreSettings
                                  join s in db.X_StoreSettings on us.FK_StoreSettingId equals s.StoreSettingId
                                  where us.FK_UserId == userId.Value
                                     && us.IsActive
                                     && us.LeftAt == null
                                     && s.IsActive
                                  orderby us.IsPrimary descending,
                                          s.StoreNameFa
                                  select new
                                  {
                                      StoreSettingId = s.StoreSettingId,
                                      StoreNameFa = s.StoreNameFa,
                                      StoreNameEn = s.StoreNameEn,
                                      LogoUrl = s.LogoUrl,
                                      IsPrimary = us.IsPrimary,
                                      RoleInStore = us.RoleInStore
                                  }).ToList();

                    return Json(new
                    {
                        success = true,
                        ActiveStoreId = activeStoreId,
                        Data = stores
                    }, JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "خطا در بارگذاری سازمان یا صنف‌ها: " + ex.Message,
                    detail = ex.ToString()
                }, JsonRequestBehavior.AllowGet);
            }
        }

        // ============================================================
        // POST: تغییر سازمان یا صنف فعال
        // ============================================================
        [HttpPost]
        public JsonResult SwitchStore(int storeSettingId)
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
                return NeedLoginResult();

            try
            {
                using (var db = new DataClassesDatabaseDataContextDataContext())
                {
                    var isMember = db.X_UserStoreSettings
                        .Any(us => us.FK_UserId == userId.Value
                                && us.FK_StoreSettingId == storeSettingId
                                && us.IsActive
                                && us.LeftAt == null);

                    if (!isMember)
                        return Json(new { success = false, message = "شما عضو این صنف یا سازمان نیستید." });

                    var user = db.X_Users.FirstOrDefault(u => u.UserId == userId.Value);
                    if (user == null)
                        return Json(new { success = false, message = "کاربر یافت نشد." });

                    user.FK_ActiveStoreSettingId = storeSettingId;
                    db.SubmitChanges();

                    if (Session != null)
                        Session["ActiveStoreSettingId"] = storeSettingId;

                    return Json(new { success = true, message = "سازمان یا صنف فعال تغییر کرد." });
                }
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "خطا در تغییر سازمان یا صنف: " + ex.Message,
                    detail = ex.ToString()
                });
            }
        }
    }
}