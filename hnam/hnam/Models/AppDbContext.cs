using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web;

namespace hnam.Models
{
    public class AppDbContext : DbContext
    {
        // Tên connection string trùng trong Web.config
        public AppDbContext() : base("ShopPAEntities") { }

        public DbSet<Users> Users { get; set; }
        public DbSet<UserInfo> UserInfos { get; set; }
        public DbSet<Cart> Carts { get; set; }
        public DbSet<CartItems> CartItems { get; set; }
        public DbSet<Orders> Orders { get; set; }
        public DbSet<OrderDetails> OrderDetails { get; set; }
        public DbSet<Products> Products { get; set; }
        public DbSet<category> Categories { get; set; }          
        public DbSet<passwordreset> PasswordResets { get; set; }  
        public DbSet<OrderHistory> OrderHistorie { get; set; }
    }
}