using hnam.Models;
using Newtonsoft.Json;
using System;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace hnam.Controllers
{
    public class AdminController : Controller
    {
        private readonly AppDbContext db = new AppDbContext();

        // Authorization Check
        protected override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            var role = Session["Role"] as string;
            if (string.IsNullOrEmpty(role) || role != "Admin")
            {
                filterContext.Result = new RedirectResult("~/Account/Login");
                return;
            }
            base.OnActionExecuting(filterContext);
        }

        // Dashboard
        public ActionResult Index()
        {
            ViewBag.TotalUsers = db.Users.Count();
            ViewBag.TotalProducts = db.Products.Count();
            ViewBag.TotalOrders = db.Orders.Count();

            // Tính doanh thu tổng — CHỈ tính Completed + Delivered
            ViewBag.TotalRevenue = db.Orders
                .Where(o =>
                    o.Status == "Completed" ||
                    o.Status == "Hoàn tất" ||
                    o.Status == "Delivered" ||
                    o.Status == "Đã giao"
                )
                .Sum(o => (decimal?)o.TotalAmount) ?? 0;

            // ======== BIỂU ĐỒ DOANH THU 7 NGÀY GẦN NHẤT ========

            DateTime today = DateTime.Now.Date;
            DateTime startDate = today.AddDays(-6);

            // Lấy dữ liệu thô từ DB
            var rawRevenue = db.Orders
                .Where(o =>
                    (o.Status == "Completed" ||
                     o.Status == "Hoàn tất" ||
                     o.Status == "Delivered" ||
                     o.Status == "Đã giao") &&
                    DbFunctions.TruncateTime(o.OrderDate) >= startDate &&
                    DbFunctions.TruncateTime(o.OrderDate) <= today
                )
                .GroupBy(o => DbFunctions.TruncateTime(o.OrderDate))
                .Select(g => new
                {
                    Date = g.Key.Value,
                    Total = g.Sum(x => (decimal?)x.TotalAmount) ?? 0
                })
                .ToList();

            // Tạo danh sách đủ 7 ngày (ngày nào không có đơn → 0)
            var fullRevenue = Enumerable.Range(0, 7)
                .Select(i => startDate.AddDays(i))
                .Select(d => new
                {
                    Date = d.ToString("dd/MM"),
                    Total = rawRevenue.FirstOrDefault(r => r.Date == d)?.Total ?? 0
                })
                .ToList();

            // Gửi dữ liệu sang View
            ViewBag.MonthLabels = JsonConvert.SerializeObject(fullRevenue.Select(r => r.Date));
            ViewBag.RevenueValues = JsonConvert.SerializeObject(fullRevenue.Select(r => r.Total));

            return View();
        }


        // ==================== USERS ====================
        public ActionResult Users(int page = 1, int pageSize = 10)
        {
            var users = db.Users.OrderByDescending(u => u.CreatedAt);

            var totalCount = users.Count();
            var data = users.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;

            return View(data);
        }

        [HttpGet]
        public ActionResult EditUser(int id)
        {
            if (id == 0)
                return RedirectToAction("Users");

            var user = db.Users.Find(id);
            if (user == null)
                return HttpNotFound();

            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EditUser(Users model)
        {
            if (!ModelState.IsValid)
                return View(model);

            try
            {
                var user = db.Users.Find(model.UserID);
                if (user == null)
                    return HttpNotFound();

                user.UserName = model.UserName;
                user.Email = model.Email;
                user.IsActive = model.IsActive;
                user.Role = model.Role;
                user.UpdatedAt = DateTime.Now;

                db.SaveChanges();

                TempData["Success"] = "Cập nhật thông tin người dùng thành công!";
                return RedirectToAction("Users");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error updating user: {ex.Message}");
                TempData["Error"] = "Lỗi khi cập nhật người dùng. Vui lòng thử lại.";
                return View(model);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteUser(int id)
        {
            try
            {
                // Kiểm tra ID hợp lệ
                if (id <= 0)
                {
                    TempData["Error"] = "ID người dùng không hợp lệ.";
                    return RedirectToAction("Users");
                }

                // Tìm user
                var user = db.Users.Find(id);
                if (user == null)
                {
                    TempData["Error"] = "Người dùng không tồn tại.";
                    return RedirectToAction("Users");
                }

                // ❌ Không cho xóa chính tài khoản đang đăng nhập
                var currentUserIdObj = Session["UserID"];
                if (currentUserIdObj != null && int.TryParse(currentUserIdObj.ToString(), out int currentUserId))
                {
                    if (currentUserId == user.UserID)
                    {
                        TempData["Error"] = "Bạn không thể xóa tài khoản đang đăng nhập!";
                        return RedirectToAction("Users");
                    }
                }

                // ❌ Không cho xóa tài khoản có đuôi email @admin.vn
                if (!string.IsNullOrEmpty(user.Email) &&
                    user.Email.EndsWith("@admin.vn", StringComparison.OrdinalIgnoreCase))
                {
                    TempData["Error"] = "Không thể xóa tài khoản admin";
                    return RedirectToAction("Users");
                }

                // ❌ Không cho xóa nếu có đơn hàng
                bool hasOrders = db.Orders.Any(o => o.UserID == id);
                if (hasOrders)
                {
                    TempData["Error"] = "Không thể xóa người dùng này vì đã phát sinh đơn hàng.";
                    return RedirectToAction("Users");
                }

                // ✔ Xóa user
                db.Users.Remove(user);
                db.SaveChanges();

                TempData["Success"] = $"Đã xóa người dùng '{user.UserName}' thành công!";
            }
            catch (Exception ex)
            {
                // Ghi log để xem lỗi chi tiết
                System.Diagnostics.Debug.WriteLine("DELETE ERROR >>> " + ex);

                // Hiển thị lỗi chính xác nhất có thể
                string err = ex.InnerException?.InnerException?.Message
                             ?? ex.InnerException?.Message
                             ?? ex.Message;

                TempData["Error"] = "Lỗi hệ thống khi xóa người dùng: " + err;
            }

            return RedirectToAction("Users");
        }


        // ==================== PRODUCTS ====================

        public ActionResult Products(string search, int page = 1, int pageSize = 10)
        {
            var products = db.Products.AsQueryable();

            if (!string.IsNullOrEmpty(search))
            {
                products = products.Where(p => p.ProductName.Contains(search) || p.Description.Contains(search));
                ViewBag.Search = search;
            }

            products = products.OrderByDescending(p => p.UpdatedAt);

            var totalCount = products.Count();
            var data = products.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            ViewBag.TotalCount = totalCount;
            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;

            return View(data);
        }

        [HttpGet]
        public ActionResult CreateProduct()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateProduct(Products model, HttpPostedFileBase ImageFile)
        {
            if (!ModelState.IsValid)
                return View(model);

            try
            {
                // Handle image upload
                if (ImageFile != null && ImageFile.ContentLength > 0)
                {
                    string uploadDir = Server.MapPath("~/Content/Images/Products/");
                    if (!Directory.Exists(uploadDir))
                        Directory.CreateDirectory(uploadDir);

                    string fileName = Path.GetFileNameWithoutExtension(ImageFile.FileName);
                    string extension = Path.GetExtension(ImageFile.FileName);
                    string uniqueName = $"{fileName}_{DateTime.Now.Ticks}{extension}";
                    string filePath = Path.Combine(uploadDir, uniqueName);

                    ImageFile.SaveAs(filePath);
                    model.ImageURL = $"/Content/Images/Products/{uniqueName}";
                }
                else
                {
                    model.ImageURL = "/Content/Images/no-image.png";
                }

                model.CreatedAt = DateTime.Now;
                model.UpdatedAt = DateTime.Now;

                db.Products.Add(model);
                db.SaveChanges();

                TempData["Success"] = "Thêm sản phẩm thành công!";
                return RedirectToAction("Products");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi khi thêm sản phẩm: " + ex.Message;
                return View(model);
            }
        }

        [HttpGet]
        public ActionResult EditProduct(int id)
        {
            if (id == 0)
                return RedirectToAction("CreateProduct");

            var product = db.Products.Find(id);
            if (product == null)
                return HttpNotFound();

            return View(product);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EditProduct(Products model, HttpPostedFileBase ImageFile)
        {
            if (!ModelState.IsValid)
                return View(model);

            try
            {
                var product = db.Products.Find(model.ProductID);
                if (product == null)
                    return HttpNotFound();

                product.ProductName = model.ProductName;
                product.Description = model.Description;
                product.Price = model.Price;
                product.UpdatedAt = DateTime.Now;

                // Handle new image upload
                if (ImageFile != null && ImageFile.ContentLength > 0)
                {
                    string uploadDir = Server.MapPath("~/Content/Images/Products/");
                    if (!Directory.Exists(uploadDir))
                        Directory.CreateDirectory(uploadDir);

                    // Delete old image if exists
                    if (!string.IsNullOrEmpty(product.ImageURL))
                    {
                        string oldPath = Server.MapPath(product.ImageURL);
                        if (System.IO.File.Exists(oldPath))
                            System.IO.File.Delete(oldPath);
                    }

                    string fileName = Path.GetFileNameWithoutExtension(ImageFile.FileName);
                    string extension = Path.GetExtension(ImageFile.FileName);
                    string uniqueName = $"{fileName}_{DateTime.Now.Ticks}{extension}";
                    string filePath = Path.Combine(uploadDir, uniqueName);

                    ImageFile.SaveAs(filePath);
                    product.ImageURL = $"/Content/Images/Products/{uniqueName}";
                }

                db.SaveChanges();
                TempData["Success"] = "Cập nhật sản phẩm thành công!";
                return RedirectToAction("Products");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi khi cập nhật sản phẩm: " + ex.Message;
                return View(model);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteProduct(int id)
        {
            try
            {
                var product = db.Products.Find(id);

                if (product == null)
                {
                    TempData["Error"] = "Sản phẩm không tồn tại.";
                    return RedirectToAction("Products");
                }

                // 📌 Không cho xóa nếu có đơn hàng liên quan
                bool hasOrder = db.OrderDetails.Any(o => o.ProductID == id);
                if (hasOrder)
                {
                    TempData["Error"] = "Không thể xóa vì sản phẩm đã có trong đơn hàng.";
                    return RedirectToAction("Products");
                }

                // 📌 Xóa hình ảnh nếu tồn tại
                if (!string.IsNullOrEmpty(product.ImageURL))
                {
                    string path = product.ImageURL;

                    // Chuẩn hóa đường dẫn
                    if (!path.StartsWith("~"))
                    {
                        if (!path.StartsWith("/"))
                            path = "~/Content/Images/Products/" + path;
                        else
                            path = "~" + path;
                    }

                    string fullPath = Server.MapPath(path);

                    if (System.IO.File.Exists(fullPath))
                    {
                        try
                        {
                            System.IO.File.Delete(fullPath);
                        }
                        catch
                        {
                            // Không crash, chỉ bỏ qua lỗi không xoá được file
                        }
                    }
                }

                // 📌 Xóa sản phẩm
                db.Products.Remove(product);
                db.SaveChanges();

                TempData["Success"] = "Xóa sản phẩm thành công!";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Delete Error >>> " + ex.ToString());

                string msg = ex.InnerException?.InnerException?.Message
                             ?? ex.InnerException?.Message
                             ?? ex.Message;

                TempData["Error"] = "Lỗi khi xóa sản phẩm: " + msg;
            }

            return RedirectToAction("Products");
        }


        // ==================== ORDERS ====================

        public ActionResult Orders(string search = "", int page = 1, int pageSize = 10)
        {
            var orders = db.Orders
                .Include("Users")
                .OrderByDescending(o => o.OrderDate)
                .AsQueryable();

            if (!string.IsNullOrEmpty(search))
            {
                orders = orders.Where(o =>
                    o.CustomerName.Contains(search) ||
                    o.Email.Contains(search) ||
                    o.Users.UserName.Contains(search) ||
                    o.Users.Email.Contains(search)
                );
                ViewBag.Search = search;
            }

            var totalCount = orders.Count();
            var data = orders.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;

            return View(data);
        }

        [HttpGet]
        public ActionResult DetailsOrder(int id)
        {
            var order = db.Orders
                .Include("OrderDetails.Products")
                .Include("Users")
                .FirstOrDefault(o => o.OrderID == id);

            if (order == null)
                return HttpNotFound();

            // Get order details
            var details = db.OrderDetails
                .Where(d => d.OrderID == id)
                .Join(db.Products,
                    d => d.ProductID,
                    p => p.ProductID,
                    (d, p) => new OrderDetailViewModel
                    {
                        ProductName = p.ProductName,
                        ImageURL = string.IsNullOrEmpty(p.ImageURL)
                            ? "~/Content/Images/Products/no-image.png"
                            : p.ImageURL,
                        Quantity = d.Quantity ?? 0,
                        Price = d.Price ?? 0,
                        Total = (d.Quantity ?? 0) * (d.Price ?? 0)
                    })
                .ToList();

            // Get user info
            UserInfo userInfo = null;
            if (order.UserID != null)
                userInfo = db.UserInfos.FirstOrDefault(u => u.UserID == order.UserID);

            var user = db.Users.FirstOrDefault(u => u.UserID == order.UserID);

            // Priority: UserInfo > Order > Default
            if (userInfo != null)
            {
                order.CustomerName = userInfo.FullName ?? order.CustomerName ?? "Không có";
                order.Phone = userInfo.Phone ?? order.Phone ?? "Không có";
                order.Address = userInfo.Address ?? order.Address ?? "Không có";
                if (!string.IsNullOrEmpty(userInfo.PaymentMethod))
                    order.PaymentMethod = userInfo.PaymentMethod;
            }

            if (user != null)
            {
                order.Email = user.Email ?? order.Email ?? "Không có";
            }

            if (string.IsNullOrEmpty(order.PaymentMethod))
                order.PaymentMethod = "Thanh toán khi nhận hàng";

            // Get order history
            var history = db.OrderHistorie
                .Where(h => h.OrderID == id)
                .OrderByDescending(h => h.UpdatedAt)
                .ToList();

            ViewBag.Details = details;
            ViewBag.History = history;

            return View(order);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteOrder(int id)
        {
            try
            {
                var order = db.Orders.FirstOrDefault(o => o.OrderID == id);
                if (order == null)
                {
                    TempData["Error"] = "Không tìm thấy đơn hàng cần xóa!";
                    return RedirectToAction("Orders");
                }

                // Delete order details first
                var details = db.OrderDetails.Where(d => d.OrderID == id).ToList();
                if (details.Any())
                    db.OrderDetails.RemoveRange(details);

                // Delete order history
                var histories = db.OrderHistorie.Where(h => h.OrderID == id).ToList();
                if (histories.Any())
                    db.OrderHistorie.RemoveRange(histories);

                // Delete order
                db.Orders.Remove(order);
                db.SaveChanges();

                TempData["Success"] = $"Đã xóa đơn hàng #{id} thành công!";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error deleting order: {ex.Message}");
                TempData["Error"] = "Lỗi khi xóa đơn hàng. Vui lòng thử lại.";
            }

            return RedirectToAction("Orders");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UpdateStatus(int id, string status)
        {
            if (string.IsNullOrEmpty(status))
            {
                TempData["Error"] = "Vui lòng chọn trạng thái hợp lệ!";
                return RedirectToAction("DetailsOrder", new { id });
            }

            try
            {
                var order = db.Orders.FirstOrDefault(o => o.OrderID == id);
                if (order == null)
                {
                    TempData["Error"] = "Không tìm thấy đơn hàng!";
                    return RedirectToAction("Orders");
                }

                // Chuẩn hóa trạng thái (hiển thị tiếng Việt cho admin, lưu tiếng Anh trong DB)
                string oldStatus = order.Status;
                string newStatusEn = status.Trim();

                // Map tiếng Việt → tiếng Anh chuẩn (để thống nhất dữ liệu)
                switch (status.Trim())
                {
                    case "Chờ xử lý":
                        newStatusEn = "Pending";
                        break;
                    case "Đang xử lý":
                        newStatusEn = "Processing";
                        break;
                    case "Đang giao":
                        newStatusEn = "Shipping";
                        break;
                    case "Đã giao":
                    case "Hoàn tất":
                        newStatusEn = "Delivered";  // hoặc "Completed" tùy bạn muốn
                        break;
                    case "Đã hủy":
                        newStatusEn = "Cancelled";
                        break;
                    default:
                        // Nếu gửi tiếng Anh rồi thì giữ nguyên
                        newStatusEn = status.Trim();
                        break;
                }


                // Kiểm tra nếu trạng thái không thay đổi → không làm gì
                if (order.Status == newStatusEn)
                {
                    TempData["Success"] = "Trạng thái đơn hàng không thay đổi.";
                    return RedirectToAction("DetailsOrder", new { id });
                }

                using (var transaction = db.Database.BeginTransaction())
                {
                    try
                    {
                        // Cập nhật trạng thái đơn hàng
                        order.Status = newStatusEn;
                        order.UpdatedAt = DateTime.Now;
                        db.SaveChanges();

                        // Ghi lịch sử thay đổi trạng thái
                        var history = new OrderHistory  // Đảm bảo model là OrderHistory (không phải OrderHistorie)
                        {
                            OrderID = id,
                            Status = newStatusEn,
                            Note = $"Trạng thái thay đổi từ \"{oldStatus}\" → \"{status}\" bởi Admin",
                            UpdatedAt = DateTime.Now
                        };
                        db.OrderHistorie.Add(history);  // Tên bảng đúng là OrderHistories
                        db.SaveChanges();

                        transaction.Commit();

                        TempData["Success"] = $"Cập nhật trạng thái thành công: {status}";
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        System.Diagnostics.Debug.WriteLine("Transaction Error: " + ex.ToString());
                        TempData["Error"] = "Lỗi khi cập nhật trạng thái. Vui lòng thử lại!";

                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("UpdateStatus Error: " + ex.ToString());
                TempData["Error"] = "Có lỗi xảy ra khi cập nhật trạng thái đơn hàng.";
            }

            return RedirectToAction("DetailsOrder", new { id });
        }


        // ==================== HELPERS ====================

        private void LogAdminActivity(string action, string target, string description)
        {
            var adminName = Session["UserName"]?.ToString() ?? "Unknown";
            db.Database.ExecuteSqlCommand(@"
                INSERT INTO AdminActivityLog (AdminUser, Action, Target, Description, CreatedAt)
                VALUES (@p0, @p1, @p2, @p3, GETDATE())",
                adminName, action, target, description);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}