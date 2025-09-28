using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyShop_Entities.Models;
using MyShop_Entities.Repositories;
using MyShop_Entities.ViewModels;
using MyShop_Utilities;
using System.Security.Claims;
using X.PagedList.Extensions;

namespace myShop_Web.Areas.Customer.Controllers
{
    [Area("Customer")]
    public class HomeController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;

        public HomeController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }
        public IActionResult Index(int? page)
        {
            var pageNumber = page ?? 1;
            var pageSize = 8;
            var products = _unitOfWork.Product.GetAll().ToPagedList(pageNumber, pageSize);

            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                var claimsIdentity = (ClaimsIdentity)User.Identity;
                var claim = claimsIdentity.FindFirst(ClaimTypes.NameIdentifier);
                if (claim != null)
                {
                    var carts = _unitOfWork.ShoppingCart.GetAll(x => x.ApplicationUserId == claim.Value).ToList();
                    var totalQty = carts.Sum(c => c.Count);
                    HttpContext.Session.SetInt32(SD.SessionKey, totalQty);
                }
            }

            return View(products);
        }
        public IActionResult Details(int ProductId)
        {
            Product product = _unitOfWork.Product.GetFirstOrDefault(x => x.Id == ProductId, include: "Category");
            if (product == null)
            {
                return RedirectToAction("index");
            }
            ShoppingCart shoppingCart = new ShoppingCart()
            {
                ProductId = ProductId,
                Product = product,
                Count = 1
            };
            return View(shoppingCart);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public IActionResult Details(ShoppingCart shoppingCart)
        {
            var claimsIdentity = User.Identity as ClaimsIdentity;
            var claim = claimsIdentity?.FindFirst(ClaimTypes.NameIdentifier);
            if (claim == null)
            {
                return RedirectToAction("Index");
            }
            shoppingCart.ApplicationUserId = claim.Value;

            ShoppingCart shoppingCart1 = _unitOfWork.ShoppingCart.GetFirstOrDefault(x => x.ApplicationUserId == claim.Value && x.ProductId == shoppingCart.ProductId);

            if (shoppingCart1 == null)
            {
                _unitOfWork.ShoppingCart.Add(shoppingCart);
                _unitOfWork.Complete();
            }
            else
            {
                _unitOfWork.ShoppingCart.IncreaseCount(shoppingCart1, shoppingCart.Count);
                _unitOfWork.Complete();
            }

            // Update session cart total quantity for the user after any add/update
            var carts = _unitOfWork.ShoppingCart.GetAll(x => x.ApplicationUserId == claim.Value).ToList();
            var totalQty = carts.Sum(c => c.Count);
            HttpContext.Session.SetInt32(SD.SessionKey, totalQty);


            return RedirectToAction("Index");
        }
    }
}
