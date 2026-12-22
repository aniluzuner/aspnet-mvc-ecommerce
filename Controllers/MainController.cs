using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Web;
using System.Web.Mvc;
using System.Web.Security;
using eticaret.DAL;
using eticaret.Models;

namespace eticaret.Controllers
{
    public class MainController : Controller
    {
        private Context db = new Context();


        public Product GetProductById(int id)
        {

            var product = db.Product. FirstOrDefault(p => p.Id == id);

            return product;
        }

        public List<Product> GetRandomProducts(List<Product> products, int count)
        {
            List<Product> randomProducts = new List<Product>();

            Random random = new Random();
            int totalProducts = products.Count;

            if (count >= totalProducts)
            {
                randomProducts = products;
            }
            else
            {
                while (randomProducts.Count < count)
                {
                    int randomIndex = random.Next(0, totalProducts);
                    Product randomProduct = products[randomIndex];

                    if (!randomProducts.Contains(randomProduct) /*&& randomProduct.isApproved == true*/)
                    {
                        randomProducts.Add(randomProduct);
                    }
                }
            }

            return randomProducts;
        }

        private const int SaltSize = 16;
        private const int KeySize = 32;
        private const int Iterations = 100000;

        private static string HashPassword(string password)
        {
            using (var rng = RandomNumberGenerator.Create())
            {
                byte[] salt = new byte[SaltSize];
                rng.GetBytes(salt);

                using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, Iterations, HashAlgorithmName.SHA256))
                {
                    byte[] key = pbkdf2.GetBytes(KeySize);
                    return $"{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(key)}";
                }
            }
        }

        private static bool VerifyPassword(string password, string storedHash)
        {
            if (string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(storedHash))
                return false;

            var parts = storedHash.Split('.');
            if (parts.Length != 3 || !int.TryParse(parts[0], out int iterations))
                return false;

            byte[] salt;
            byte[] expectedKey;
            try
            {
                salt = Convert.FromBase64String(parts[1]);
                expectedKey = Convert.FromBase64String(parts[2]);
            }
            catch (FormatException)
            {
                return false;
            }

            using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256))
            {
                byte[] actualKey = pbkdf2.GetBytes(expectedKey.Length);
                return SlowEquals(actualKey, expectedKey);
            }
        }

        private static bool SlowEquals(byte[] a, byte[] b)
        {
            int diff = a.Length ^ b.Length;
            for (int i = 0; i < a.Length && i < b.Length; i++)
                diff |= a[i] ^ b[i];
            return diff == 0;
        }

        private static HashSet<string> ParseCsvSet(string csv)
        {
            if (string.IsNullOrWhiteSpace(csv))
                return new HashSet<string>();

            return new HashSet<string>(
                csv.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                   .Select(s => s.Trim())
            );
        }

        // GET: Main
        [Route("")]
        public ActionResult Index()
        {
            ViewBag.HazirSistemler = GetRandomProducts(db.Product.Where(p => p.CategoryID == 3).ToList(), 3);
            ViewBag.HaftaninUrunleri = GetRandomProducts(db.Product.ToList(), 4);
            ViewBag.SizinIcinUrunler = GetRandomProducts(db.Product.ToList(), 8);

            return View();
        }


        [HttpGet]
        [Route("giris")]
        public ActionResult Login(String ReturnUrl)
        {

            if (ReturnUrl == "/Admin")
            {
                return RedirectToAction("AdminLogin");
            }


            return View();
        }

        [HttpPost]
        public ActionResult CustomerLogin(FormCollection form)
        {
            string email = form["Email"]?.Trim();
            string password = form["Password"];

            if (!string.IsNullOrEmpty(form["Register"]))
            {
                if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
                    return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

                bool emailExists = db.Customer.Any(c => c.Email == email);
                if (emailExists)
                    return new HttpStatusCodeResult(HttpStatusCode.Conflict);

                Customer customer = new Customer
                {
                    Name = form["Name"],
                    Surname = form["Surname"],
                    Email = email,
                    Password = HashPassword(password)
                };

                db.Customer.Add(customer);
                db.SaveChanges();

                FormsAuthentication.SetAuthCookie(customer.Id.ToString(), false);
                return RedirectToAction("Index");
            }

            if (!string.IsNullOrEmpty(form["Login"]))
            {
                if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
                    return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

                var customer = db.Customer.FirstOrDefault(c => c.Email == email);

                if (customer != null && VerifyPassword(password, customer.Password))
                {
                    FormsAuthentication.SetAuthCookie(customer.Id.ToString(), false);
                    return RedirectToAction("Index");
                }

                ModelState.AddModelError("", "E-posta veya şifre hatalı.");
                Response.StatusCode = 400;
                Response.TrySkipIisCustomErrors = true;
                return View("Login");
            }

            return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
        }

        [HttpGet]
        [Route("saticigiris")]
        public ActionResult SellerLogin()
        {
            return View();
        }

        [HttpPost]
        [Route("saticigiris")]
        public ActionResult SellerLogin(FormCollection form)
        {
            string email = (form["email"] ?? form["Email"])?.Trim();
            string password = form["password"] ?? form["Password"];

            if (!string.IsNullOrEmpty(form["Register"]))
            {
                if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
                    return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

                if (db.Seller.Any(s => s.Email == email))
                    return new HttpStatusCodeResult(HttpStatusCode.Conflict);

                Seller seller = new Seller
                {
                    Name = form["name"] ?? form["Name"],
                    Email = email,
                    Password = HashPassword(password)
                };

                db.Seller.Add(seller);
                db.SaveChanges();

                return RedirectToAction("SellerLogin");
            }

            if (!string.IsNullOrEmpty(form["Login"]))
            {
                if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
                    return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

                var seller = db.Seller.FirstOrDefault(s => s.Email == email);

                if (seller != null && VerifyPassword(password, seller.Password))
                {
                    FormsAuthentication.SetAuthCookie(seller.Id.ToString(), false);
                    return RedirectToAction("AddProduct", "Seller");
                }

                ModelState.AddModelError("", "E-posta veya şifre hatalı.");
                return View();
            }

            return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
        }

        [Route("admingiris")]
        public ActionResult AdminLogin()
        {
            return View();
        }

        private static readonly string AdminPasswordHash = HashPassword("admin");

        [HttpPost]
        public ActionResult AdminLoginControl(FormCollection form)
        {
            string username = form["username"]?.Trim();
            string password = form["password"];

            string adminUsername = ConfigurationManager.AppSettings["AdminUsername"] ?? "admin";
            string configuredHash = ConfigurationManager.AppSettings["AdminPasswordHash"];
            string expectedHash = (!string.IsNullOrWhiteSpace(configuredHash) && !configuredHash.Contains("SALT"))
                ? configuredHash
                : AdminPasswordHash;

            if (username == adminUsername &&
                !string.IsNullOrEmpty(password) &&
                VerifyPassword(password, expectedHash))
            {
                FormsAuthentication.SetAuthCookie("admin", false);
                return RedirectToAction("Index", "Admin");
            }

            ModelState.AddModelError("", "Kullanıcı adı veya şifre hatalı.");
            return View("AdminLogin");
        }

        [Authorize]
        [Route("cikis")]
        public ActionResult Logout()
        {
            FormsAuthentication.SignOut();
            return RedirectToAction("Index");
        }

        [HttpGet]
        [Route("urun")]
        public ActionResult Product(int id)
        {
            var product = GetProductById(id);
            if (product == null)
                return HttpNotFound();

            var seller = db.Seller.FirstOrDefault(s => s.Id == product.SellerID);
            ViewBag.SellerName = seller != null ? seller.Name : string.Empty;

            return View(product);
        }

        [HttpGet]
        [Route("urunler")]
        public ActionResult Products(int CategoryID)
        {
            ViewBag.CategoryID = CategoryID;
            ViewBag.CategoryName = db.Category.Where(s => s.Id == CategoryID).FirstOrDefault().Name;
            ViewBag.SubCategories = db.SubCategory.Where(c=> c.ParentCategoryID == CategoryID.ToString()).ToList();
            ViewBag.Brands = db.Brand.ToList();
            ViewBag.Sellers = db.Seller.ToList();

            return View();
        }

        [Route("Sepet")]
        public ActionResult Cart()
        {
            return View();
        }


        [Route("Hakkimizda")]
        public ActionResult About()
        {
            return View();
        }

        public class OrderViewModel
        {
            public int OrderId { get; set; }
            public string ProductName { get; set; }
            public int ProductQuantity { get; set; }
            public decimal TotalPrice { get; set; }
            public string SellerName { get; set; }
            public string Status { get; set; }
            public DateTime Date { get; set; }
        }

        [Authorize]
        public ActionResult Orders()
        {
            int? customerId = int.TryParse(User.Identity.Name, out int parsedId) ? (int?)parsedId : null;

            var ordersQuery = db.Order.AsQueryable();
            if (customerId.HasValue)
            {
                ordersQuery = ordersQuery.Where(o => o.CustomerId == customerId.Value);
            }

            var orders = ordersQuery.ToList();
            var products = db.Product.ToDictionary(p => p.Id);
            var sellers = db.Seller.ToDictionary(s => s.Id);

            var orderViewModels = orders.Select(order =>
            {
                int.TryParse(order.ProductID, out int productId);
                products.TryGetValue(productId, out var product);
                sellers.TryGetValue(order.SellerId, out var seller);

                decimal unitPrice = product != null ? Convert.ToDecimal(product.Price) : 0m;

                return new OrderViewModel
                {
                    OrderId = order.OrderId,
                    ProductName = product != null ? product.Name : "Ürün bulunamadı",
                    SellerName = seller != null ? seller.Name : null,
                    ProductQuantity = order.piece,
                    TotalPrice = unitPrice * order.piece,
                    Status = order.status,
                    Date = order.orderTime
                };
            }).ToList();

            return View(orderViewModels);
        }

        [Authorize]
        public ActionResult CreateOrder()
        {
            var cart = Request.Cookies["cart"];
            if (cart == null || string.IsNullOrWhiteSpace(cart.Value))
            {
                return RedirectToAction("Cart");
            }

            if (!int.TryParse(User.Identity.Name, out int customerId))
            {
                return new HttpStatusCodeResult(HttpStatusCode.Forbidden);
            }

            var cartItems = cart.Value.Split(',');
            Random rand = new Random();
            int orderId = rand.Next(10000, 99999);

            using (var tx = db.Database.BeginTransaction())
            {
                try
                {
                    foreach (var item in cartItems)
                    {
                        var itemParts = item.Split(':');
                        if (itemParts.Length != 2 ||
                            !int.TryParse(itemParts[0], out int productId) ||
                            !int.TryParse(itemParts[1], out int quantity) ||
                            quantity <= 0)
                        {
                            continue;
                        }

                        var product = db.Product.FirstOrDefault(p => p.Id == productId);
                        if (product == null || product.Stock < quantity)
                        {
                            tx.Rollback();
                            ModelState.AddModelError("", "Bazı ürünler için yeterli stok bulunmuyor.");
                            return RedirectToAction("Cart");
                        }

                        Order order = new Order
                        {
                            OrderId = orderId,
                            ProductID = productId.ToString(),
                            piece = quantity,
                            SellerId = product.SellerID,
                            CustomerId = customerId,
                            status = "Onay Bekliyor",
                            orderTime = DateTime.Now
                        };

                        db.Order.Add(order);
                        product.Stock -= quantity;
                    }

                    db.SaveChanges();
                    tx.Commit();
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }

            var expiredCookie = new HttpCookie("cart") { Expires = DateTime.Now.AddDays(-1) };
            Response.Cookies.Add(expiredCookie);
            return RedirectToAction("Orders");
        }


        [HttpGet]
        public JsonResult GetProductJson(int ProductID)
        {
            try
            {
                var product = db.Product.FirstOrDefault(p => p.Id == ProductID);


                return Json(product, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Hata oluştu: " + ex.Message });
            }
        }


        [HttpGet]
        public JsonResult FilterProducts(string SortBy, string CategoryID, string subCategoryID, string Brands, string MinPrice, string MaxPrice, string Rating, string Sellers)
        {
            try
            {
                var query = db.Product.AsQueryable().ToList();

                if (!string.IsNullOrWhiteSpace(CategoryID) && int.TryParse(CategoryID, out int categoryId))
                {
                    query = query.Where(p => p.CategoryID == categoryId).ToList();
                }

                if (!string.IsNullOrWhiteSpace(subCategoryID) && int.TryParse(subCategoryID, out int subCatId))
                {
                    query = query.Where(p => p.SubCategoryID == subCatId).ToList();
                }

                var brandSet = ParseCsvSet(Brands);
                if (brandSet.Count > 0)
                {
                    query = query.Where(p => brandSet.Contains(Convert.ToString(p.BrandID))).ToList();
                }

                if (!string.IsNullOrWhiteSpace(MinPrice) && decimal.TryParse(MinPrice, out decimal minPrice))
                {
                    query = query.Where(p => Convert.ToDecimal(p.Price) >= minPrice).ToList();
                }

                if (!string.IsNullOrWhiteSpace(MaxPrice) && decimal.TryParse(MaxPrice, out decimal maxPrice))
                {
                    query = query.Where(p => Convert.ToDecimal(p.Price) <= maxPrice).ToList();
                }

                if (!string.IsNullOrWhiteSpace(Rating) && double.TryParse(Rating, out double rating))
                {
                    query = query.Where(p => p.Rating >= rating).ToList();
                }

                var sellerSet = ParseCsvSet(Sellers);
                if (sellerSet.Count > 0)
                {
                    query = query.Where(p => sellerSet.Contains(Convert.ToString(p.SellerID))).ToList();
                }

                if (!string.IsNullOrWhiteSpace(SortBy))
                {
                    switch (SortBy)
                    {
                        case "FiyatArtan":
                            query = query.OrderBy(p => p.Price).ToList();
                            break;
                        case "FiyatAzalan":
                            query = query.OrderByDescending(p => p.Price).ToList();
                            break;
                        case "PuanArtan":
                            query = query.OrderBy(p => p.Rating).ToList();
                            break;
                        case "PuanAzalan":
                            query = query.OrderByDescending(p => p.Rating).ToList();
                            break;
                        default:
                            query = query.OrderBy(p => p.Name).ToList();
                            break;
                    }
                }

                return Json(query, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Hata oluştu " + ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }


    }
}
