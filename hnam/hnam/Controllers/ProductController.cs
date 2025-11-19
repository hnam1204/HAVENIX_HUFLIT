using hnam.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace hnam.Controllers
{
    public class ProductController : Controller
    {
        // GET: Product
        private readonly AppDbContext db = new AppDbContext();
        public ActionResult Index(int page = 1, int pageSize = 8)
        {
            // Đếm tổng số sản phẩm
            int totalProducts = db.Products.Count();

            // Tính tổng số trang
            int totalPages = (int)Math.Ceiling((double)totalProducts / pageSize);

            // Lấy danh sách sản phẩm theo trang
            var products = db.Products
                             .OrderBy(p => p.ProductID)
                             .Skip((page - 1) * pageSize)
                             .Take(pageSize)
                             .ToList();

            // Gửi dữ liệu phân trang sang View
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;

            return View(products);
        }
        // Trang chi tiết sản phẩm
        public ActionResult Details(int id)
        {
            var product = db.Products.Find(id);
            if (product == null)
                return HttpNotFound();
            return View(product);
        }
    }
}