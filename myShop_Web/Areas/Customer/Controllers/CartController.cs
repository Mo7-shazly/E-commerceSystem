using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using MyShop_Entities.Models;
using MyShop_Entities.Repositories;
using MyShop_Entities.ViewModels;
using MyShop_Utilities;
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
            shoppingCartVM.OrderHeader.OrderDate = DateTime.Now;
            shoppingCartVM.OrderHeader.ApplicationUserId = claim.Value;
            
            // Calculate total and assign to OrderHeader.TotalPrice
            decimal totalPrice = 0;
            foreach (var cart in shoppingCartVM.CartsList)
            {
                totalPrice += (cart.Product.Price * cart.Count);
            }
            shoppingCartVM.TotalCarts = totalPrice;
            shoppingCartVM.OrderHeader.TotalPrice = totalPrice;
            
            _unitOfWork.OrderHeader.Add(shoppingCartVM.OrderHeader);
            _unitOfWork.Complete();

            foreach (var item in shoppingCartVM.CartsList)
            {
                OrderDetail orderDetail = new OrderDetail()
                {
                    OrderHeaderId = shoppingCartVM.OrderHeader.Id,
                    ProductId = item.ProductId,
                    Price = item.Product.Price,
                    Count = item.Count
                };
                _unitOfWork.OrderDetail.Add(orderDetail);
                _unitOfWork.Complete();
            }

            // Clear shopping cart after order is placed
            List<ShoppingCart> shoppingCarts = _unitOfWork.ShoppingCart.GetAll(u => u.ApplicationUserId == claim.Value).ToList();
            _unitOfWork.ShoppingCart.RemoveRange(shoppingCarts);
            _unitOfWork.Complete();
            
            // Update session cart quantity
            SetCartSessionTotalQuantity(claim.Value);
            
            // Redirect to order confirmation page
            return RedirectToAction(nameof(OrderConfirmation), new { id = shoppingCartVM.OrderHeader.Id });
        }
        public IActionResult OrderConfirmation(int id)
        {
            OrderHeader orderHeader = _unitOfWork.OrderHeader.GetFirstOrDefault(u => u.Id == id, include: "ApplicationUser");
            if (orderHeader == null)
            {
                return RedirectToAction("Index", "Home");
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
