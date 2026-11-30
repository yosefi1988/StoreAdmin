using System;
using System.Linq;
using System.Web.Mvc;
using WebApplicationStoreAdmin.Models;
using WebApplicationStoreAdmin.Models.ViewModel;

namespace WebApplicationStoreAdmin.Controllers
{
    public class ContactMessageController : Controller
    {
        // ============ INDEX ============
        public ActionResult Index()
        {
            var db = new DataClassesDatabaseDataContext();
                        var model = db.X_ContactMessages
                          .OrderByDescending(c => c.ContactMessageId)
                          .Select(c => new ContactMessageViewModel
                          {
                              ContactMessageId = c.ContactMessageId,
                              FullName = c.FullName,
                              Email = c.Email,
                              PhoneNumber = c.PhoneNumber,
                              Message = c.Message,
                              IsRead = c.IsRead,
                              IsActive = c.IsActive,
                              CreatedAt = c.CreatedAt,
                              MessageType = c.MessageType,
                              Subject = c.Subject,
                              ImageUrl1 = c.ImageUrl1,
                              ImageUrl2 = c.ImageUrl2
                          })
                          .ToList();

            return View(model);
        }

        // ============ DETAILS ============
        public ActionResult Details(int id)
        {
            var db = new DataClassesDatabaseDataContext();

            var entity = db.X_ContactMessages.FirstOrDefault(c => c.ContactMessageId == id);
            if (entity == null) return HttpNotFound();

            var model = MapToViewModel(entity);
            return View(model);
        }

        // ============ CREATE (GET) ============
        public ActionResult Create()
        {
            var model = new ContactMessageViewModel
            {
                CreatedAt = DateTime.Now,
                IsActive = true,
                IsRead = false
            };
            return View(model);
        }

        // ============ CREATE (POST) ============
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(ContactMessageViewModel model)
        {
            if (ModelState.IsValid)
            {
                var db = new DataClassesDatabaseDataContext();

                var entity = new X_ContactMessage
                {
                    FullName = model.FullName,
                    Email = model.Email,
                    PhoneNumber = model.PhoneNumber,
                    Message = model.Message,
                    IsRead = model.IsRead,
                    IsActive = model.IsActive,
                    CreatedAt = model.CreatedAt == default(DateTime) ? DateTime.Now : model.CreatedAt,
                    MessageType = model.MessageType,
                    Subject = model.Subject,
                    ImageUrl1 = model.ImageUrl1,
                    ImageUrl2 = model.ImageUrl2
                };

                db.X_ContactMessages.InsertOnSubmit(entity);
                db.SubmitChanges();

                return RedirectToAction("Index");
            }
            return View(model);
        }

        // ============ EDIT (GET) ============
        public ActionResult Edit(int id)
        {
            var db = new DataClassesDatabaseDataContext();

            var entity = db.X_ContactMessages.FirstOrDefault(c => c.ContactMessageId == id);
            if (entity == null) return HttpNotFound();

            var model = MapToViewModel(entity);
            return View(model);
        }

        // ============ EDIT (POST) ============
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(ContactMessageViewModel model)
        {
            if (ModelState.IsValid)
            {
                var db = new DataClassesDatabaseDataContext();

                var entity = db.X_ContactMessages.FirstOrDefault(c => c.ContactMessageId == model.ContactMessageId);
                if (entity == null) return HttpNotFound();

                entity.FullName = model.FullName;
                entity.Email = model.Email;
                entity.PhoneNumber = model.PhoneNumber;
                entity.Message = model.Message;
                entity.IsRead = model.IsRead;
                entity.IsActive = model.IsActive;
                entity.MessageType = model.MessageType;
                entity.Subject = model.Subject;
                entity.ImageUrl1 = model.ImageUrl1;
                entity.ImageUrl2 = model.ImageUrl2;

                db.SubmitChanges();
                return RedirectToAction("Index");
            }
            return View(model);
        }

        // ============ DELETE (GET) ============
        public ActionResult Delete(int id)
        {
            var db = new DataClassesDatabaseDataContext();

            var entity = db.X_ContactMessages.FirstOrDefault(c => c.ContactMessageId == id);
            if (entity == null) return HttpNotFound();

            var model = MapToViewModel(entity);
            return View(model);
        }

        // ============ DELETE (POST) ============
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            var db = new DataClassesDatabaseDataContext();

            var entity = db.X_ContactMessages.FirstOrDefault(c => c.ContactMessageId == id);
            if (entity != null)
            {
                db.X_ContactMessages.DeleteOnSubmit(entity);
                db.SubmitChanges();
            }

            return RedirectToAction("Index");
        }

        // ============ HELPER ============
        private ContactMessageViewModel MapToViewModel(X_ContactMessage c)
        {
            return new ContactMessageViewModel
            {
                ContactMessageId = c.ContactMessageId,
                FullName = c.FullName,
                Email = c.Email,
                PhoneNumber = c.PhoneNumber,
                Message = c.Message,
                IsRead = c.IsRead,
                IsActive = c.IsActive,
                CreatedAt = c.CreatedAt,
                MessageType = c.MessageType,
                Subject = c.Subject,
                ImageUrl1 = c.ImageUrl1,
                ImageUrl2 = c.ImageUrl2
            };
        }
    }
}