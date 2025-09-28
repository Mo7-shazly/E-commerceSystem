using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ActionConstraints;
using Microsoft.AspNetCore.Mvc.Rendering;
using MyShop_DataAccess.Data;
using MyShop_Entities.Models;
using MyShop_Entities.Repositories;
using MyShop_Entities.ViewModels;
using MyShop_Utilities;

namespace myShop_Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = SD.AdminRole)]

    public class ProductController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IWebHostEnvironment _webHostEnvironment;
        public ProductController(IUnitOfWork unitOfWork, IWebHostEnvironment webHostEnvironment)
        {
            _unitOfWork = unitOfWork;
            _webHostEnvironment = webHostEnvironment;
        }
        public IActionResult Index()
        {
            return View();
        }
        public IActionResult GetData()
        {
            var products = _unitOfWork.Product.GetAll(include:"Category");
            return Json(new {data = products});
        }
        [HttpGet]
        public IActionResult Create()
        {
            ProductVM productsVM = new ProductVM()
            {
                Product = new Product(),
                CategoryList = _unitOfWork.Category.GetAll().Select(x => new SelectListItem() {
                    Text = x.Name,
                    Value = x.Id.ToString()
                })
            };
            return View(productsVM);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(ProductVM productVM, IFormFile file)
        {
            if (ModelState.IsValid)
            {
                var rootPath = _webHostEnvironment.WebRootPath;
                if (file != null)
                {
                    var fileName = Guid.NewGuid().ToString();
                    var upload = Path.Combine(rootPath, @"images/products");
                    var ext = Path.GetExtension(file.FileName);
                    using (var filestream = new FileStream(Path.Combine(upload, fileName + ext), FileMode.Create))
                    {
                        file.CopyTo(filestream);
                    }
                    productVM.Product.Image = @"images/products/" + fileName + ext;
                }
                _unitOfWork.Product.Add(productVM.Product);
                _unitOfWork.Complete();
                TempData["Create"] = "Data has created successfully!";
                return RedirectToAction("Index");
            }
            return View(productVM);
        }
        [HttpGet]
        public IActionResult Edit(int? id)
        {
            var product = _unitOfWork.Product.GetFirstOrDefault(x => x.Id == id);
            if (product == null)
            {
                return NotFound();
            }
            var productVM = new ProductVM()
            {
                Product = product,
                CategoryList = _unitOfWork.Category.GetAll().Select(x => new SelectListItem()
                {
                    Text = x.Name,
                    Value = x.Id.ToString()
                })
            };
            return View(productVM);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(ProductVM productVM, IFormFile? file)
        {
            if (ModelState.IsValid)
            {
                var rootPath = _webHostEnvironment.WebRootPath;
                
                if (file != null)
                {
                    if (productVM.Product.Image != null)
                    {
                        var oldPic = Path.Combine(rootPath, productVM.Product.Image);
                        if (System.IO.File.Exists(oldPic))
                        {
                            System.IO.File.Delete(oldPic);
                        }
                    }
                    var fileName = Guid.NewGuid().ToString();
                    var upload = Path.Combine(rootPath, @"images/products");
                    var ext = Path.GetExtension(file.FileName);
                    using (var filestream = new FileStream(Path.Combine(upload, fileName + ext), FileMode.Create))
                    {
                        file.CopyTo(filestream);
                    }
                    productVM.Product.Image = @"images/products/" + fileName + ext;
                }
                _unitOfWork.Product.Update(productVM.Product);
                _unitOfWork.Complete();
                TempData["Update"] = "Data has updated successfully!";
                return RedirectToAction("Index");
            }
            return View(productVM);
        }
        
        [HttpDelete]
        public IActionResult DeleteProduct(int? id)
        {
            var product = _unitOfWork.Product.GetFirstOrDefault(x => x.Id == id);
            if (product == null)
            {
                return Json(new {success = false, message = "This product doesn't exist!"});
            }
            _unitOfWork.Product.Remove(product);
            var oldPic = Path.Combine(_webHostEnvironment.WebRootPath, product.Image);
            if (System.IO.File.Exists(oldPic))
            {
                System.IO.File.Delete(oldPic);
            }
            _unitOfWork.Complete();
            TempData["Delete"] = "Data has deleted successfully!";
            return Json(new { success = true, message = "This product has been deleted!" });
        }
    }
}
