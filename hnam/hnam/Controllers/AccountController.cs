using hnam.Models;
using System;
using System.Linq;
using System.Web.Mvc;

namespace hnam.Controllers
{
    public class AccountController : Controller
    {
        private readonly AppDbContext db = new AppDbContext();

        // ============================
        // 🟩 ĐĂNG KÝ (GET)
        // ============================
        [HttpGet]
        public ActionResult Register()
        {
            // Nếu là admin → về trang quản trị
            if (Session["Role"] != null && Session["Role"].ToString() == "Admin")
                return RedirectToAction("Index", "Admin");

            // Nếu đã đăng nhập user → về trang chủ
            if (Session["UserID"] != null)
                return RedirectToAction("Index", "Home");

            return View();
        }

        // 🟩 ĐĂNG KÝ (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Register(
            string fullname,
            string phone,
            string address,
            string city,
            string email,
            string password,
            string confirmPassword,
            string paymentMethod)
        {
            if (string.IsNullOrWhiteSpace(fullname) || string.IsNullOrWhiteSpace(phone) ||
                string.IsNullOrWhiteSpace(address) || string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password))
            {
                ViewBag.Error = "⚠️ Vui lòng nhập đầy đủ thông tin.";
                return View();
            }

            if (password != confirmPassword)
            {
                ViewBag.Error = "⚠️ Mật khẩu xác nhận không khớp.";
                return View();
            }

            if (db.Users.Any(u => u.Email == email))
            {
                ViewBag.Error = "⚠️ Email này đã tồn tại trong hệ thống.";
                return View();
            }

            string validPayment = paymentMethod == "Chuyển khoản ngân hàng"
                ? paymentMethod
                : "Thanh toán tiền mặt";

            var newUser = new Users
            {
                UserName = fullname,
                Email = email,
                PasswordHash = password,
                Role = "Customer",
                CreatedAt = DateTime.Now
            };
            db.Users.Add(newUser);
            db.SaveChanges();

            var info = new UserInfo
            {
                UserID = newUser.UserID,
                FullName = fullname,
                Phone = phone,
                Address = address,
                City = city,
                PaymentMethod = validPayment
            };
            db.UserInfos.Add(info);
            db.SaveChanges();

            Session["UserID"] = newUser.UserID;
            Session["UserName"] = newUser.UserName;
            Session["PaymentMethod"] = validPayment;
            Session["Role"] = "Customer";

            TempData["Success"] = "🎉 Đăng ký thành công! Chào mừng bạn đến với HAVENIX.";
            return RedirectToAction("Index", "Home");
        }

        // ============================
        // 🟦 ĐĂNG NHẬP (GET)
        // ============================
        [HttpGet]
        public ActionResult Login()
        {
            // Nếu là admin → về trang quản trị
            if (Session["Role"] != null && Session["Role"].ToString() == "Admin")
                return RedirectToAction("Index", "Admin");

            // Nếu đã đăng nhập user → về trang chủ
            if (Session["UserID"] != null)
                return RedirectToAction("Index", "Home");

            return View();
        }

        // 🟦 ĐĂNG NHẬP (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(string email, string password)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                ViewBag.Error = "⚠️ Vui lòng nhập đầy đủ thông tin.";
                return View();
            }

            var user = db.Users.FirstOrDefault(u => u.Email == email && u.PasswordHash == password);
            if (user == null)
            {
                ViewBag.Error = "❌ Gmail hoặc mật khẩu không đúng.";
                return View();
            }

            // Cập nhật lần đăng nhập cuối
            user.LastLogin = DateTime.Now;
            db.SaveChanges();

            // Gán session
            Session["UserID"] = user.UserID;
            Session["UserName"] = user.UserName;
            Session["Role"] = user.Role;

            // Nếu là admin → về trang quản trị
            if (user.Role == "Admin")
                return RedirectToAction("Index", "Admin");

            // Nếu là user → load thêm phương thức thanh toán
            var info = db.UserInfos.FirstOrDefault(u => u.UserID == user.UserID);
            Session["PaymentMethod"] = info?.PaymentMethod ?? "Thanh toán tiền mặt";

            // Nếu user đến từ checkout → trả về giỏ hàng
            if (TempData["CheckoutRedirect"] != null)
                return RedirectToAction("Checkout", "Cart");

            return RedirectToAction("Index", "Home");
        }

        // ============================
        // 🟥 ĐĂNG XUẤT
        // ============================
        public ActionResult Logout()
        {
            Session.Clear();
            TempData["Success"] = "🚪 Bạn đã đăng xuất.";
            return RedirectToAction("Index", "Home");
        }

        // ============================
        // ✅ KIỂM TRA ĐĂNG NHẬP (AJAX)
        // ============================
        [HttpGet]
        public ActionResult CheckLogin()
        {
            bool isLoggedIn = Session["UserID"] != null;
            return Json(new { isLoggedIn }, JsonRequestBehavior.AllowGet);
        }

        // ============================
        // 👤 TRANG THÔNG TIN CÁ NHÂN
        // ============================
        [HttpGet]
        public ActionResult MyProfile()
        {
            // Nếu là admin → về trang quản trị
            if (Session["Role"] != null && Session["Role"].ToString() == "Admin")
                return RedirectToAction("Index", "Admin");

            if (Session["UserID"] == null)
                return RedirectToAction("Login");

            int userId = (int)Session["UserID"];
            var userInfo = db.UserInfos.FirstOrDefault(u => u.UserID == userId);
            if (userInfo == null)
            {
                TempData["Error"] = "❌ Không tìm thấy thông tin người dùng.";
                return RedirectToAction("Login");
            }

            var orders = db.Orders
                .Where(o => o.UserID == userId)
                .OrderByDescending(o => o.OrderDate)
                .ToList();

            ViewBag.Orders = orders;
            return View(userInfo);
        }

        // 👤 CẬP NHẬT THÔNG TIN
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult MyProfile(string fullName, string phone, string address, string city, string paymentMethod)
        {
            if (Session["UserID"] == null)
                return RedirectToAction("Login");

            int userId = (int)Session["UserID"];
            var userInfo = db.UserInfos.FirstOrDefault(u => u.UserID == userId);
            if (userInfo == null)
            {
                TempData["Error"] = "❌ Không tìm thấy thông tin người dùng.";
                return RedirectToAction("Login");
            }

            // Cập nhật thông tin
            userInfo.FullName = fullName;
            userInfo.Phone = phone;
            userInfo.Address = address;
            userInfo.City = city;
            userInfo.PaymentMethod = paymentMethod;
            db.SaveChanges();

            Session["PaymentMethod"] = paymentMethod;
            TempData["Success"] = "✅ Cập nhật thông tin thành công!";

            var orders = db.Orders
                .Where(o => o.UserID == userId)
                .OrderByDescending(o => o.OrderDate)
                .ToList();

            ViewBag.Orders = orders;
            return View(userInfo);
        }
        // ============================
        // 🔵 QUÊN MẬT KHẨU (GET)
        // ============================
        [AllowAnonymous]
        [HttpGet]
        public ActionResult ForgotPassword()
        {
            return View();
        }

        // ============================
        // 🔵 QUÊN MẬT KHẨU (POST)
        // ============================
        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ForgotPassword(string email)
        {
            if (string.IsNullOrEmpty(email))
            {
                TempData["Error"] = "⚠️ Vui lòng nhập email.";
                return View();
            }

            var user = db.Users.FirstOrDefault(u => u.Email == email);
            if (user == null)
            {
                TempData["Error"] = "❌ Email không tồn tại.";
                return View();
            }

            string token = Guid.NewGuid().ToString();
            DateTime expires = DateTime.Now.AddMinutes(10);

            db.PasswordResets.Add(new passwordreset
            {
                userid = user.UserID,
                token = token,
                expiresat = expires,
                isused = false,
                createdat = DateTime.Now
            });
            db.SaveChanges();

            string resetLink = Url.Action("ResetPassword", "Account",
                new { token = token }, Request.Url.Scheme);

            SendEmail(email,
                "Đặt lại mật khẩu",
                $"Nhấn vào link dưới đây để đặt lại mật khẩu (hết hạn sau 10 phút):<br>" +
                $"<a href='{resetLink}'>Reset Password</a>");

            TempData["Success"] = "📧 Link đặt lại mật khẩu đã được gửi đến email.";
            return View();
        }


        // ============================
        // 🟠 RESET PASSWORD (GET)
        // ============================
        [AllowAnonymous]
        public ActionResult ResetPassword(string token)
        {
            if (string.IsNullOrEmpty(token))
                return RedirectToAction("Login");

            var reset = db.PasswordResets.FirstOrDefault(t =>
                t.token == token &&
                t.isused == false &&
                t.expiresat > DateTime.Now
            );

            if (reset == null)
            {
                TempData["Error"] = "❌ Link đặt lại mật khẩu không hợp lệ hoặc đã hết hạn.";
                return RedirectToAction("Login");
            }

            ViewBag.Token = token;
            return View();
        }


        // ============================
        // 🟠 RESET PASSWORD (POST)
        // ============================
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public ActionResult ResetPassword(string token, string newPassword, string confirmPassword)
        {
            if (newPassword != confirmPassword)
            {
                TempData["Error"] = "⚠️ Mật khẩu xác nhận không khớp.";
                ViewBag.Token = token;
                return View();
            }

            var reset = db.PasswordResets.FirstOrDefault(t =>
                t.token == token &&
                t.isused == false &&
                t.expiresat > DateTime.Now
            );

            if (reset == null)
            {
                TempData["Error"] = "❌ Link không hợp lệ hoặc đã hết hạn.";
                return RedirectToAction("Login");
            }

            var user = db.Users.Find(reset.userid);
            if (user == null)
            {
                TempData["Error"] = "❌ Không tìm thấy tài khoản.";
                return RedirectToAction("Login");
            }

            user.PasswordHash = newPassword;  // Bạn chưa dùng hash nên giữ nguyên
            reset.isused = true;

            db.SaveChanges();

            TempData["Success"] = "✅ Mật khẩu đã được đặt lại thành công!";
            return RedirectToAction("Login");
        }


        // ============================
        // 🔔 HÀM GỬI EMAIL
        // ============================
        private void SendEmail(string to, string subject, string body)
        {
            var smtp = new System.Net.Mail.SmtpClient
            {
                Host = "smtp.gmail.com",
                Port = 587,
                EnableSsl = true,
                DeliveryMethod = System.Net.Mail.SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false,
                Credentials = new System.Net.NetworkCredential(
                    "tkgeminiplus@gmail.com",     // Gmail của bạn
                    "qwjlpogpmrksprxg"            // App Password 16 ký tự
                )
            };

            var msg = new System.Net.Mail.MailMessage();
            msg.To.Add(to);

            // ⚠️ PHẢI TRÙNG VỚI EMAIL SMTP
            msg.From = new System.Net.Mail.MailAddress("tkgeminiplus@gmail.com", "HAVENIX Support");

            msg.Subject = subject;
            msg.Body = body;
            msg.IsBodyHtml = true;

            smtp.Send(msg);
        }

    }
}
