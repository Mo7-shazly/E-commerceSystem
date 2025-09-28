using MyShop_Entities.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MyShop_Entities.ViewModels
{
    public class ShoppingCartVM
    {
        public IEnumerable<ShoppingCart> CartsList { get; set; } = new List<ShoppingCart>();
        public OrderHeader OrderHeader { get; set; }
        public decimal TotalCarts { get; set; }
    }
}
