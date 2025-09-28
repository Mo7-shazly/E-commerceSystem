using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using MyShop_Entities.Models;
using MyShop_Entities.Repositories;
using MyShop_Entities.ViewModels;
using MyShop_Utilities;
using Stripe.Checkout;
using System.Security.Claims;

namespace myShop_Web.Areas.Customer.Controllers
{
    [Area("Customer")]
    public class CartController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        public CartController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }
        public ShoppingCartVM shoppingCartVM { get; set; } = new();

        private void SetCartSessionTotalQuantity(string? applicationUserId)
        {
            if (string.IsNullOrEmpty(applicationUserId))
            {
                HttpContext.Session.SetInt32(SD.SessionKey, 0);
                return;
            }
            var carts = _unitOfWork.ShoppingCart.GetAll(u => u.ApplicationUserId == applicationUserId).ToList();
            var totalQty = carts.Sum(c => c.Count);
            HttpContext.Session.SetInt32(SD.SessionKey, totalQty);
        }
        [Authorize]
        public IActionResult Index()
        {
            var claimsIdentity = User.Identity as ClaimsIdentity;
            var claim = claimsIdentity?.FindFirst(ClaimTypes.NameIdentifier);
            if (claim == null)
            {
                return RedirectToAction("Index", "Home");
            }

            shoppingCartVM = new ShoppingCartVM()
            {
                CartsList = _unitOfWork.ShoppingCart.GetAll(u => u.ApplicationUserId == claim.Value, include: "Product")
            };
            foreach (var cart in shoppingCartVM.CartsList)
            {
                shoppingCartVM.TotalCarts += (cart.Product.Price * cart.Count);
            }
            SetCartSessionTotalQuantity(claim.Value);
            
            return View(shoppingCartVM);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName("Summary")]
        public IActionResult POSTSummary(ShoppingCartVM shoppingCartVM)
        {
            var claimsIdentity = User.Identity as ClaimsIdentity;
            var claim = claimsIdentity?.FindFirst(ClaimTypes.NameIdentifier);
            if (claim == null)
            {
                return RedirectToAction("Index", "Home");
            }

            shoppingCartVM.CartsList = _unitOfWork.ShoppingCart.GetAll(u => u.ApplicationUserId == claim.Value, include: "Product");

            // Ensure OrderHeader is initialized
            if (shoppingCartVM.OrderHeader == null)
            {
                shoppingCartVM.OrderHeader = new OrderHeader();
            }

            shoppingCartVM.OrderHeader.OrderStatus = SD.Pending;
            shoppingCartVM.OrderHeader.PaymentStatus = SD.Pending;
            shoppingCartVM.OrderHeader.OrderDate = DateTime.Now;
            shoppingCartVM.OrderHeader.ApplicationUserId = claim.Value;
            
            // Calculate total and assign to OrderHeader.TotalPrice
            decimal totalPrice = 0;
            foreach (var cart in shoppingCartVM.CartsList)
            {
                totalPrice += (cart.Product.Price * cart.Count);
            }
            shoppingCartVM.TotalCarts = totalPrice;
            shoppingCartVM.OrderHeader.TotalPrice = totalPrice; // This line was missing!
            
            _unitOfWork.OrderHeader.Add(shoppingCartVM.OrderHeader);
            _unitOfWork.Complete();

            foreach (var item in shoppingCartVM.CartsList)
            {
                OrderDetail orderDetail = new OrderDetail()
                {
                    OrderHeaderId = shoppingCartVM.OrderHeader.Id, // Use OrderHeaderId
                    ProductId = item.ProductId,
                    Price = item.Product.Price,
                    Count = item.Count
                };
                _unitOfWork.OrderDetail.Add(orderDetail);
                _unitOfWork.Complete();
            }

            // Build domain dynamically to match the current environment/port (IIS Express/Kestrel)
            var domain = $"{Request.Scheme}://{Request.Host.Value}/";
            var options = new Stripe.Checkout.SessionCreateOptions
            {
                PaymentMethodTypes = new List<string> { "card" },
                LineItems = shoppingCartVM.CartsList.Select(item => new Stripe.Checkout.SessionLineItemOptions
                {
                    PriceData = new Stripe.Checkout.SessionLineItemPriceDataOptions
                    {
                        UnitAmount = (long)(item.Product.Price * 100), // السعر بـ cents
                        Currency = "usd",
                        ProductData = new Stripe.Checkout.SessionLineItemPriceDataProductDataOptions
                        {
                            Name = item.Product.Name
                        },
                    },
                    Quantity = item.Count
                }).ToList(),
                Mode = "payment",
                SuccessUrl = domain + $"Customer/Cart/OrderConfirmation?id={shoppingCartVM.OrderHeader.Id}",
                CancelUrl = domain + "Customer/Cart/Index",
            };
            var service = new SessionService();
            Session session = service.Create(options);

            // Save session info to OrderHeader
            shoppingCartVM.OrderHeader.SessionId = session.Id;
            _unitOfWork.OrderHeader.Update(shoppingCartVM.OrderHeader);
            _unitOfWork.Complete();

            Response.Headers.Append("Location", session.Url);
            return new StatusCodeResult(303);
        }
        public IActionResult OrderConfirmation(int id)
        {
            OrderHeader orderHeader = _unitOfWork.OrderHeader.GetFirstOrDefault(u => u.Id == id, include: "ApplicationUser");
            if (orderHeader == null || string.IsNullOrEmpty(orderHeader.SessionId))
            {
                return RedirectToAction("Index", "Home");
            }

            var service = new SessionService();
            Session session;
            try
            {
                session = service.Get(orderHeader.SessionId);
            }
            catch (Exception)
            {
                // إذا حدث خطأ أثناء جلب الـ Session من Stripe
                return RedirectToAction("Index", "Home");
            }

            // تحقق من حالة الدفع
            if (session.PaymentStatus?.ToLower() == "paid")
            {
                orderHeader.PaymentStatus = SD.Approved; // استخدم قيمة نصية مباشرة
                orderHeader.OrderStatus = SD.Approved;
                orderHeader.PaymentIntentId = session.PaymentIntentId;

                _unitOfWork.OrderHeader.Update(orderHeader);
                _unitOfWork.Complete();
            }
            // حول ApplicationUserId إلى string للمقارنة
            List<ShoppingCart> shoppingCarts = _unitOfWork.ShoppingCart.GetAll(u => u.ApplicationUserId == orderHeader.ApplicationUserId).ToList();
            _unitOfWork.ShoppingCart.RemoveRange(shoppingCarts);
            _unitOfWork.Complete();
            if (!string.IsNullOrEmpty(orderHeader.ApplicationUserId))
            {
                SetCartSessionTotalQuantity(orderHeader.ApplicationUserId);
            }
            return View(id);
        }
        [Authorize]
        public IActionResult Summary()
        {
            var claimsIdentity = User.Identity as ClaimsIdentity;
            var claim = claimsIdentity?.FindFirst(ClaimTypes.NameIdentifier);
            if (claim == null)
            {
                return RedirectToAction("Index", "Home");
            }

            shoppingCartVM = new ShoppingCartVM()
            {
                CartsList = _unitOfWork.ShoppingCart.GetAll(u => u.ApplicationUserId == claim.Value, include: "Product"),
                OrderHeader = new()
            };

            shoppingCartVM.OrderHeader.ApplicationUser = _unitOfWork.ApplicationUser.GetFirstOrDefault(u => u.Id == claim.Value);
            shoppingCartVM.OrderHeader.Name = shoppingCartVM.OrderHeader.ApplicationUser.Name;
            shoppingCartVM.OrderHeader.Address = shoppingCartVM.OrderHeader.ApplicationUser.Address;
            shoppingCartVM.OrderHeader.Phone = shoppingCartVM.OrderHeader.ApplicationUser.PhoneNumber;
            shoppingCartVM.OrderHeader.City = shoppingCartVM.OrderHeader.ApplicationUser.City;

            foreach (var cart in shoppingCartVM.CartsList)
            {
                shoppingCartVM.TotalCarts += (cart.Product.Price * cart.Count);
            }
            return View(shoppingCartVM);
        }

        public IActionResult Plus(int cartId)
        {
            var cart = _unitOfWork.ShoppingCart.GetFirstOrDefault(u => u.Id == cartId);
            if (cart == null)
            {
                return RedirectToAction(nameof(Index));
            }
            _unitOfWork.ShoppingCart.IncreaseCount(cart, 1);
            _unitOfWork.Complete();
            SetCartSessionTotalQuantity(cart.ApplicationUserId);
            return RedirectToAction(nameof(Index));
        }
        public IActionResult Minus(int cartId)
        {
            var cart = _unitOfWork.ShoppingCart.GetFirstOrDefault(u => u.Id == cartId);
            if (cart == null)
            {
                return RedirectToAction(nameof(Index));
            }

            if (cart.Count <= 1)
            {
                _unitOfWork.ShoppingCart.Remove(cart);
                _unitOfWork.Complete();
                SetCartSessionTotalQuantity(cart.ApplicationUserId);
                return RedirectToAction("Index", "Home");
            }
            else
            {
                _unitOfWork.ShoppingCart.DecreaseCount(cart, 1);
            }
            _unitOfWork.Complete();
            SetCartSessionTotalQuantity(cart.ApplicationUserId);
            return RedirectToAction(nameof(Index));
        }

        public IActionResult Remove(int cartId)
        {
            var cart = _unitOfWork.ShoppingCart.GetFirstOrDefault(u => u.Id == cartId);
            if (cart == null)
            {
                return RedirectToAction(nameof(Index));
            }
            _unitOfWork.ShoppingCart.Remove(cart);
            _unitOfWork.Complete();
            SetCartSessionTotalQuantity(cart.ApplicationUserId);
            return RedirectToAction(nameof(Index));
        }
    }
}
