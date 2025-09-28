
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyShop_Entities.Models;
using MyShop_Entities.Repositories;
using MyShop_Entities.ViewModels;
using MyShop_Utilities;
using Stripe;

namespace myShop_Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = SD.AdminRole)]

    public class OrderController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;

        public OrderController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public IActionResult Index()
        {
            return View();
        }
        [HttpGet]
        public IActionResult GetData()
        {
            IEnumerable<OrderHeader> orderHeaders;
            orderHeaders = _unitOfWork.OrderHeader.GetAll(include:"ApplicationUser");
            return Json(new { data = orderHeaders});
        }
        [HttpGet]
        public IActionResult Details(int orderid)
        {
            if (orderid <= 0)
            {
                return NotFound();
            }
            
            var orderHeader = _unitOfWork.OrderHeader.GetFirstOrDefault(u => u.Id == orderid, include: "ApplicationUser");
            if (orderHeader == null)
            {
                return NotFound();
            }
            
            OrderVM orderVM = new OrderVM()
            {
                OrderHeader = orderHeader,
                OrderDetails = _unitOfWork.OrderDetail.GetAll(x => x.OrderHeaderId == orderid, include: "Product")
            };
            return View(orderVM);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateOrderDetails(OrderVM orderVM)
        {
            var orderFromDb = _unitOfWork.OrderHeader.GetFirstOrDefault(u => u.Id == orderVM.OrderHeader.Id, include: "ApplicationUser");
            orderFromDb.Name = orderVM.OrderHeader.Name;
            orderFromDb.Address = orderVM.OrderHeader.Address;
            orderFromDb.City = orderVM.OrderHeader.City;
            orderFromDb.Phone = orderVM.OrderHeader.Phone;
            if (!string.IsNullOrEmpty(orderVM.OrderHeader.Carrier))
            {
                orderFromDb.Carrier = orderVM.OrderHeader.Carrier;
            }
            if (!string.IsNullOrEmpty(orderVM.OrderHeader.TrackingNumber))
            {
                orderFromDb.TrackingNumber = orderVM.OrderHeader.TrackingNumber;
            }
            _unitOfWork.OrderHeader.Update(orderFromDb);
            _unitOfWork.Complete();
            TempData["Update"] = "Data has updated successfully!";
            return RedirectToAction(nameof(Details), new { orderid = orderFromDb.Id });
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult StartProcess(OrderVM orderVM)
        {
            _unitOfWork.OrderHeader.UpdateOrderStatus(orderVM.OrderHeader.Id, SD.Proccessing, null);
            _unitOfWork.Complete();
            TempData["Update"] = "Order status has updated successfully!";
            return RedirectToAction(nameof(Details), new { orderid = orderVM.OrderHeader.Id });
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult StartShipping(OrderVM orderVM)
        {
            var orderFromDb = _unitOfWork.OrderHeader.GetFirstOrDefault(u => u.Id == orderVM.OrderHeader.Id, include: "ApplicationUser");
            orderFromDb.OrderStatus = SD.Shipped;
            orderFromDb.ShippingDate = DateTime.Now;
            if (!string.IsNullOrEmpty(orderVM.OrderHeader.Carrier))
            {
                orderFromDb.Carrier = orderVM.OrderHeader.Carrier;
            }
            if (!string.IsNullOrEmpty(orderVM.OrderHeader.TrackingNumber))
            {
                orderFromDb.TrackingNumber = orderVM.OrderHeader.TrackingNumber;
            }
            _unitOfWork.OrderHeader.Update(orderFromDb);
            _unitOfWork.Complete();
            TempData["Update"] = "Order has been shipped successfully!";
            return RedirectToAction(nameof(Details), new { orderid = orderVM.OrderHeader.Id });
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CancelOrder(OrderVM orderVM)
        {
            var orderFromDb = _unitOfWork.OrderHeader.GetFirstOrDefault(u => u.Id == orderVM.OrderHeader.Id, include: "ApplicationUser");
            if (orderFromDb.PaymentStatus == SD.Approved)
            {
                var options = new RefundCreateOptions
                {
                    PaymentIntent = orderFromDb.PaymentIntentId,
                    Reason = "requested_by_customer"
                };
                var service = new RefundService();
                Refund refund = service.Create(options);
                _unitOfWork.OrderHeader.UpdateOrderStatus(orderFromDb.Id, SD.Cancelled, SD.Refund);
            }
            else
            {
                _unitOfWork.OrderHeader.UpdateOrderStatus(orderFromDb.Id, SD.Cancelled, SD.Cancelled);
            }
            TempData["Update"] = "Order has been cancelled successfully!";
            return RedirectToAction(nameof(Details), new { orderid = orderVM.OrderHeader.Id });
        }
            
    }
}
