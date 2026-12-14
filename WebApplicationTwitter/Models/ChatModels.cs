using System;
using System.Collections.Generic;

namespace WebApplicationTwitter.Models
{
    public class ChatUserVM
    {
        public int UserId { get; set; }
        public string DisplayName { get; set; }
        public string UserName { get; set; }
        public string ProfileImageUrl { get; set; }

        public string Initial
        {
            get
            {
                if (!string.IsNullOrEmpty(DisplayName)) return DisplayName.Substring(0, 1);
                if (!string.IsNullOrEmpty(UserName)) return UserName.Substring(0, 1);
                return "?";
            }
        }
    }

    public class ChatMessageVM
    {
        public long MessageId { get; set; }
        public int ConversationId { get; set; }
        public int SenderId { get; set; }
        public string SenderName { get; set; }
        public string MessageType { get; set; } // Text | Image | Voice
        public string Body { get; set; }
        public string AttachmentUrl { get; set; }
        public string AttachmentName { get; set; }
        public int? DurationSeconds { get; set; }
        public DateTime SentAt { get; set; }
        public bool IsRead { get; set; }
        public bool IsMine { get; set; }
    }

    public class ChatConversationVM
    {
        public int ConversationId { get; set; }
        public int OtherUserId { get; set; }
        public string OtherName { get; set; }
        public string OtherImageUrl { get; set; }
        public string LastMessage { get; set; }
        public DateTime? LastMessageAt { get; set; }
        public int UnreadCount { get; set; }

        public string OtherInitial
        {
            get
            {
                if (!string.IsNullOrEmpty(OtherName)) return OtherName.Substring(0, 1);
                return "?";
            }
        }
    }

    public class ChatIndexVM
    {
        public int CurrentUserId { get; set; }
        public string CurrentUserName { get; set; }
        public string CurrentUserImageUrl { get; set; }
        public List<ChatUserVM> Users { get; set; } = new List<ChatUserVM>();
        public List<ChatConversationVM> Conversations { get; set; } = new List<ChatConversationVM>();
        public int? TargetUserId { get; set; }
    }
}