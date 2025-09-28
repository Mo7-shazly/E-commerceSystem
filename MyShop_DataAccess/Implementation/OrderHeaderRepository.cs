using MyShop_DataAccess.Data;
using MyShop_Entities.Models;
using MyShop_Entities.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MyShop_DataAccess.Implementation
{
    public class OrderHeaderRepository : GenericRepository<OrderHeader>, IOrderHeaderRepository
    {
        private readonly ApplicationDbContext _context;

        public OrderHeaderRepository(ApplicationDbContext context) : base(context) 
        {
            _context = context;
        }

        public void Update(OrderHeader orderHeader)
        {
            _context.OrderHeaders.Update(orderHeader);
        }

        public void UpdateOrderStatus(int id, string OrderStatus, string PaymentStatus)
        {
            var orderHeaderInDb = _context.OrderHeaders.FirstOrDefault(orderHeader => orderHeader.Id == id);
            if (orderHeaderInDb != null)
            {
                orderHeaderInDb.OrderStatus = OrderStatus;
                orderHeaderInDb.PaymentDate = DateTime.Now;
                if (!string.IsNullOrEmpty(PaymentStatus))
                {
                    orderHeaderInDb.PaymentDate = DateTime.Now;
                    orderHeaderInDb.PaymentIntentId = PaymentStatus;
                }
            }
        }
    }
}
