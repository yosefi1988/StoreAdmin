using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Script.Serialization;
using WebApplicationTwitter.Models;
using WebApplicationTwitter.Services; // برای SessionTokenService

namespace WebApplicationTwitter.Controllers
{
    public class ChatController : BaseController
    {
        private readonly string _conn =
            ConfigurationManager.ConnectionStrings["balabar1_balabarkaranConnectionString"].ConnectionString;

        private const string UploadFolder = "~/Uploads/Chat";

        public ActionResult Index(int? userId)
        {
            var currentUser = GetCurrentUser();
            if (currentUser == null)
                return RedirectToAction("Index", "Login");

            var model = new ChatIndexVM
            {
                CurrentUserId = currentUser.UserId,
                CurrentUserName = GetDisplayName(currentUser.UserId),
                CurrentUserImageUrl = currentUser.ProfileImageUrl,
                Users = GetAllUsers(currentUser.UserId),
                Conversations = GetConversations(currentUser.UserId),
                TargetUserId = userId
            };

            return View(model);
        }

        [HttpPost]
        public JsonResult StartConversation(int otherUserId)
        {
            var me = GetCurrentUser();
            if (me == null) return Json(new { success = false, message = "ابتدا وارد شوید" });
            if (me.UserId == otherUserId) return Json(new { success = false, message = "نمی‌توانید با خودتان چت کنید" });

            int a = Math.Min(me.UserId, otherUserId);
            int b = Math.Max(me.UserId, otherUserId);

            using (var conn = new SqlConnection(_conn))
            {
                conn.Open();
                var find = new SqlCommand("SELECT ConversationId FROM X_Conversations WHERE FK_UserId1=@a AND FK_UserId2=@b", conn);
                find.Parameters.AddWithValue("@a", a);
                find.Parameters.AddWithValue("@b", b);
                var existing = find.ExecuteScalar();

                int convId;
                if (existing != null)
                {
                    convId = (int)existing;
                }
                else
                {
                    var ins = new SqlCommand("INSERT INTO X_Conversations(FK_UserId1, FK_UserId2) OUTPUT INSERTED.ConversationId VALUES(@a,@b)", conn);
                    ins.Parameters.AddWithValue("@a", a);
                    ins.Parameters.AddWithValue("@b", b);
                    convId = (int)ins.ExecuteScalar();
                }

                return Json(new
                {
                    success = true,
                    conversationId = convId,
                    otherName = GetDisplayName(otherUserId)
                });
            }
        }

        [HttpGet]
        public ContentResult GetMessages(int conversationId, long? afterId)
        {
            var me = GetCurrentUser();
            if (me == null)
                return JsonRaw(new { success = false, message = "ابتدا وارد شوید" });
            if (!IsMember(conversationId, me.UserId))
                return JsonRaw(new { success = false, message = "دسترسی ندارید" });

            var list = new List<object>();

            using (var conn = new SqlConnection(_conn))
            {
                conn.Open();
                var sql = @"
                    SELECT m.MessageId, m.FK_ConversationId, m.FK_SenderId,
                           COALESCE(NULLIF(LTRIM(RTRIM(ISNULL(u.FirstName,'') + ' ' + ISNULL(u.LastName,''))), ''), u.UserName) AS SenderName,
                           m.MessageType, m.Body, m.AttachmentUrl, m.AttachmentName,
                           m.DurationSeconds, m.SentAt, m.IsRead
                    FROM X_Messages m
                    JOIN X_Users u ON u.UserId = m.FK_SenderId
                    WHERE m.FK_ConversationId = @c
                      AND (@after IS NULL OR m.MessageId > @after)
                    ORDER BY m.MessageId ASC";

                var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@c", conversationId);
                cmd.Parameters.AddWithValue("@after", (object)afterId ?? DBNull.Value);

                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        var senderId = r.GetInt32(2);
                        list.Add(new
                        {
                            messageId = r.GetInt64(0),
                            conversationId = r.GetInt32(1),
                            senderId = senderId,
                            senderName = r.GetString(3),
                            messageType = r.GetString(4),
                            body = r.IsDBNull(5) ? null : r.GetString(5),
                            attachmentUrl = r.IsDBNull(6) ? null : r.GetString(6),
                            attachmentName = r.IsDBNull(7) ? null : r.GetString(7),
                            durationSeconds = r.IsDBNull(8) ? (int?)null : r.GetInt32(8),
                            sentAt = r.GetDateTime(9).ToString("o"), // فرمت ISO برای JS
                            isRead = r.GetBoolean(10),
                            isMine = senderId == me.UserId
                        });
                    }
                }

                // علامت خوانده شدن
                var mark = new SqlCommand("UPDATE X_Messages SET IsRead=1 WHERE FK_ConversationId=@c AND FK_SenderId<>@u AND IsRead=0", conn);
                mark.Parameters.AddWithValue("@c", conversationId);
                mark.Parameters.AddWithValue("@u", me.UserId);
                mark.ExecuteNonQuery();
            }

            return JsonRaw(new { success = true, messages = list });
        }

        [HttpPost]
        public JsonResult SendText(int conversationId, string body)
        {
            var me = GetCurrentUser();
            if (me == null) return Json(new { success = false, message = "ابتدا وارد شوید" });
            if (string.IsNullOrWhiteSpace(body)) return Json(new { success = false, message = "متن خالی است" });
            if (!IsMember(conversationId, me.UserId)) return Json(new { success = false, message = "دسترسی ندارید" });

            return InsertMessage(conversationId, me.UserId, "Text", body.Trim(), null, null, null);
        }

        [HttpPost]
        public JsonResult SendImage(int conversationId, HttpPostedFileBase file)
        {
            var me = GetCurrentUser();
            if (me == null) return Json(new { success = false, message = "ابتدا وارد شوید" });
            if (file == null || file.ContentLength == 0) return Json(new { success = false, message = "فایلی انتخاب نشده" });
            if (!IsMember(conversationId, me.UserId)) return Json(new { success = false, message = "دسترسی ندارید" });

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            var allowed = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
            if (!allowed.Contains(ext)) return Json(new { success = false, message = "فقط عکس مجاز است" });
            if (file.ContentLength > 5 * 1024 * 1024) return Json(new { success = false, message = "حجم عکس بیش از ۵ مگابایت است" });

            var savedPath = SaveFile(file, "images");
            if (savedPath == null) return Json(new { success = false, message = "خطا در ذخیره فایل" });

            return InsertMessage(conversationId, me.UserId, "Image", null, savedPath, file.FileName, null);
        }

        [HttpPost]
        public JsonResult SendVoice(int conversationId, HttpPostedFileBase file, int? duration)
        {
            var me = GetCurrentUser();
            if (me == null) return Json(new { success = false, message = "ابتدا وارد شوید" });
            if (file == null || file.ContentLength == 0) return Json(new { success = false, message = "فایلی انتخاب نشده" });
            if (!IsMember(conversationId, me.UserId)) return Json(new { success = false, message = "دسترسی ندارید" });

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            var allowed = new[] { ".webm", ".ogg", ".mp3", ".wav", ".m4a" };
            if (!allowed.Contains(ext)) return Json(new { success = false, message = "فرمت ویس مجاز نیست" });
            if (file.ContentLength > 10 * 1024 * 1024) return Json(new { success = false, message = "حجم ویس بیش از ۱۰ مگابایت است" });

            var savedPath = SaveFile(file, "voices");
            if (savedPath == null) return Json(new { success = false, message = "خطا در ذخیره فایل" });

            return InsertMessage(conversationId, me.UserId, "Voice", null, savedPath, file.FileName, duration);
        }

        // ================= متدهای کمکی =================

        private ContentResult JsonRaw(object data)
        {
            var json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
            return Content(json.Serialize(data), "application/json");
        }

        private JsonResult InsertMessage(int convId, int senderId, string type, string body, string attachmentUrl, string attachmentName, int? duration)
        {
            using (var conn = new SqlConnection(_conn))
            {
                conn.Open();
                var ins = new SqlCommand(@"
                    INSERT INTO X_Messages (FK_ConversationId, FK_SenderId, MessageType, Body, AttachmentUrl, AttachmentName, DurationSeconds)
                    OUTPUT INSERTED.MessageId, INSERTED.SentAt
                    VALUES(@c, @s, @t, @b, @url, @name, @dur)", conn);
                ins.Parameters.AddWithValue("@c", convId);
                ins.Parameters.AddWithValue("@s", senderId);
                ins.Parameters.AddWithValue("@t", type);
                ins.Parameters.AddWithValue("@b", (object)body ?? DBNull.Value);
                ins.Parameters.AddWithValue("@url", (object)attachmentUrl ?? DBNull.Value);
                ins.Parameters.AddWithValue("@name", (object)attachmentName ?? DBNull.Value);
                ins.Parameters.AddWithValue("@dur", (object)duration ?? DBNull.Value);

                long msgId;
                DateTime sentAt;
                using (var r = ins.ExecuteReader())
                {
                    r.Read();
                    msgId = r.GetInt64(0);
                    sentAt = r.GetDateTime(1);
                }

                var upd = new SqlCommand("UPDATE X_Conversations SET LastMessageAt=@t WHERE ConversationId=@c", conn);
                upd.Parameters.AddWithValue("@t", sentAt);
                upd.Parameters.AddWithValue("@c", convId);
                upd.ExecuteNonQuery();

                return Json(new { success = true, messageId = msgId });
            }
        }

        private string SaveFile(HttpPostedFileBase file, string subFolder)
        {
            try
            {
                var folder = Server.MapPath(UploadFolder + "/" + subFolder);
                if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
                var ext = Path.GetExtension(file.FileName);
                var name = Guid.NewGuid().ToString("N") + ext;
                file.SaveAs(Path.Combine(folder, name));
                return "/Uploads/Chat/" + subFolder + "/" + name;
            }
            catch { return null; }
        }

        private bool IsMember(int convId, int userId)
        {
            using (var conn = new SqlConnection(_conn))
            {
                conn.Open();
                var cmd = new SqlCommand("SELECT COUNT(*) FROM X_Conversations WHERE ConversationId=@c AND (FK_UserId1=@u OR FK_UserId2=@u)", conn);
                cmd.Parameters.AddWithValue("@c", convId);
                cmd.Parameters.AddWithValue("@u", userId);
                return (int)cmd.ExecuteScalar() > 0;
            }
        }

        private List<ChatUserVM> GetAllUsers(int excludeUserId)
        {
            var list = new List<ChatUserVM>();
            using (var conn = new SqlConnection(_conn))
            {
                conn.Open();
                var cmd = new SqlCommand("SELECT UserId, UserName, FirstName, LastName, ProfileImageUrl FROM X_Users WHERE IsActive = 1 AND UserId <> @u ORDER BY UserId", conn);
                cmd.Parameters.AddWithValue("@u", excludeUserId);
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        var fn = r.IsDBNull(2) ? "" : r.GetString(2);
                        var ln = r.IsDBNull(3) ? "" : r.GetString(3);
                        var un = r.IsDBNull(1) ? "" : r.GetString(1);
                        var display = (fn + " " + ln).Trim();
                        if (string.IsNullOrEmpty(display)) display = un;

                        list.Add(new ChatUserVM
                        {
                            UserId = r.GetInt32(0),
                            UserName = un,
                            DisplayName = display,
                            ProfileImageUrl = r.IsDBNull(4) ? null : r.GetString(4)
                        });
                    }
                }
            }
            return list;
        }

        private List<ChatConversationVM> GetConversations(int userId)
        {
            var list = new List<ChatConversationVM>();
            using (var conn = new SqlConnection(_conn))
            {
                conn.Open();
                var cmd = new SqlCommand(@"
                    SELECT c.ConversationId,
                           CASE WHEN c.FK_UserId1=@u THEN c.FK_UserId2 ELSE c.FK_UserId1 END AS OtherId,
                           u.UserName, u.FirstName, u.LastName, u.ProfileImageUrl,
                           c.LastMessageAt,
                           (SELECT TOP 1 CASE WHEN m.MessageType='Text' THEN m.Body WHEN m.MessageType='Image' THEN N'📷 عکس' WHEN m.MessageType='Voice' THEN N'🎤 ویس' ELSE N'' END FROM X_Messages m WHERE m.FK_ConversationId=c.ConversationId ORDER BY m.MessageId DESC) AS LastMsg,
                           (SELECT COUNT(*) FROM X_Messages m WHERE m.FK_ConversationId=c.ConversationId AND m.FK_SenderId<>@u AND m.IsRead=0) AS Unread
                    FROM X_Conversations c
                    JOIN X_Users u ON u.UserId = CASE WHEN c.FK_UserId1=@u THEN c.FK_UserId2 ELSE c.FK_UserId1 END
                    WHERE (c.FK_UserId1=@u OR c.FK_UserId2=@u) AND c.LastMessageAt IS NOT NULL
                    ORDER BY c.LastMessageAt DESC", conn);
                cmd.Parameters.AddWithValue("@u", userId);
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        var fn = r.IsDBNull(3) ? "" : r.GetString(3);
                        var ln = r.IsDBNull(4) ? "" : r.GetString(4);
                        var un = r.IsDBNull(2) ? "" : r.GetString(2);
                        var display = (fn + " " + ln).Trim();
                        if (string.IsNullOrEmpty(display)) display = un;

                        list.Add(new ChatConversationVM
                        {
                            ConversationId = r.GetInt32(0),
                            OtherUserId = r.GetInt32(1),
                            OtherName = display,
                            OtherImageUrl = r.IsDBNull(5) ? null : r.GetString(5),
                            LastMessageAt = r.IsDBNull(6) ? (DateTime?)null : r.GetDateTime(6),
                            LastMessage = r.IsDBNull(7) ? null : r.GetString(7),
                            UnreadCount = r.GetInt32(8)
                        });
                    }
                }
            }
            return list;
        }

        private X_User GetCurrentUser()
        {
            var token = Request.Cookies["auth_token"]?.Value;
            if (string.IsNullOrEmpty(token)) return null;

            var tokenService = new SessionTokenService();
            var session = tokenService.ValidateToken(token);
            if (session == null) return null;

            using (var db = new DataClassesDatabaseDataContextDataContext())
            {
                return db.X_Users.FirstOrDefault(u => u.UserId == session.UserId);
            }
        }

        private string GetDisplayName(int userId)
        {
            using (var db = new DataClassesDatabaseDataContextDataContext())
            {
                var u = db.X_Users.FirstOrDefault(x => x.UserId == userId);
                if (u == null) return "کاربر";
                var full = ((u.FirstName ?? "") + " " + (u.LastName ?? "")).Trim();
                if (!string.IsNullOrEmpty(full)) return full;
                if (!string.IsNullOrEmpty(u.UserName)) return u.UserName;
                return u.MobileNumber;
            }
        }

        public int GetTotalUnreadCount(int userId)
        {
            using (var conn = new SqlConnection(_conn))
            {
                conn.Open();
                var cmd = new SqlCommand(@"
            SELECT COUNT(*) 
            FROM X_Messages m
            JOIN X_Conversations c ON c.ConversationId = m.FK_ConversationId
            WHERE (c.FK_UserId1 = @u OR c.FK_UserId2 = @u)
              AND m.FK_SenderId <> @u
              AND m.IsRead = 0", conn);
                cmd.Parameters.AddWithValue("@u", userId);
                return (int)cmd.ExecuteScalar();
            }
        }
    }
}