using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelMID
{
    public class ReceiptWaresDeleted1C : IdReceipt
    {
        public eTypeAuditReceipt TypeAuditReceipt { get; set; }
        /// <summary>
        /// Дата чека
        /// </summary>
        public DateTime Date { get; set; }
        /// <summary>
        /// Номер чека в 1С
        /// </summary>
        public string Number { get { return NumberReceipt1C; } }
        /// <summary>
        /// Номер каси
        /// </summary>
        public int NumberCashDesk { get; set; }
        public string NumberCashDesk1C { get; set; }
        /// <summary>
        /// Штрихкод касирів
        /// </summary>
        public string BarCodeCashier { get; set; }
        /// <summary>
        /// Порядок (Sort)
        /// </summary>
        public int Order { get; set; }
        public long CodeWares { get; set; }
        /// <summary>
        /// Час вставки рядка.
        /// </summary>
        public DateTime DateCreate { get; set; }
        public decimal Quantity { get; set; }
        public decimal QuantityOld { get; set; }
    }

}
