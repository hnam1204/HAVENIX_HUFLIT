using hnam.Controllers;
using hnam.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;

namespace hnam.Controllers
{
    public class OrderController : Controller
    {
        private readonly AppDbContext db = new AppDbContext();

        // 🧾 GET: /Order/Checkout
        public ActionResult Checkout()
        {
            var cart = Session["Cart"] as List<CartItem>;
            if (cart == null || !cart.Any())
                return RedirectToAction("Index", "Cart");

            return View();
        }

        // 🧾 POST: /Order/Checkout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Checkout(string name, string email, string phone, string address, string note)
        {
            var cart = Session["Cart"] as List<CartItem>;
            if (cart == null || !cart.Any())
                return RedirectToAction("Index", "Cart");

            int? userId = Session["UserID"] as int?;
            string payment = Session["PaymentMethod"]?.ToString() ?? "Thanh toán tiền mặt";

            // ✅ Tạo đơn hàng có đầy đủ thông tin khách
            var order = new Orders
            {
                UserID = userId ?? 0,
                CustomerName = name,
                Email = email,
                Phone = phone,
                Address = address,
                Note = note,
                PaymentMethod = payment,
                TotalAmount = cart.Sum(x => x.Price * x.Quantity),
                OrderDate = DateTime.Now,
                Status = "Pending"
            };

            db.Orders.Add(order);
            db.SaveChanges();

            // ✅ Thêm chi tiết đơn hàng
            foreach (var item in cart)
            {
                var detail = new OrderDetails
                {
                    OrderID = order.OrderID,
                    ProductID = item.ProductID,
                    Quantity = item.Quantity,
                    Price = item.Price,
                    Size = item.Size // 👈 thêm dòng này để lưu Size
                };
                db.OrderDetails.Add(detail);
            }

            db.SaveChanges();

            // ✅ Dọn giỏ hàng
            Session.Remove("Cart");

            ViewBag.Message = "🎉 Đặt hàng thành công!";
            ViewBag.OrderID = order.OrderID;
            return View("OrderSuccess", order);
        }
    }
}