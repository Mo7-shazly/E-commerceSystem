using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyShop_Entities.Repositories;
using MyShop_Utilities;

namespace myShop_Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = SD.AdminRole)]
    public class DashboardController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;

        public DashboardController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public IActionResult Index()
        {
            ViewBag.TotalUsers = _unitOfWork.ApplicationUser.GetAll().Count();
            ViewBag.TotalOrders = _unitOfWork.OrderHeader.GetAll().Count();
            ViewBag.Products = _unitOfWork.Product.GetAll().Count();
            ViewBag.ApprovedOrders = _unitOfWork.OrderHeader.GetAll(u => u.OrderStatus == SD.Approved).Count();
            return View();
        }
    }
}
