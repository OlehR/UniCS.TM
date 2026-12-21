using ModelMID.Equipments.Vchasno;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Utils;
namespace ModelMID.Equipments
{

    public class ZReport //: IdReceipt
    {
        Encoding win1251 = Encoding.GetEncoding("windows-1251");
        public ZReport() { }

        public ZReport(Responce<ResponceReport> pRRR,string pTextReport=null)
        {
            var pR = pRRR.info;
            NumberReport = pR.docno.ToInt();
            FiscalNumber = pR.fisid;
            Pays = pR.pays?.Select(p => new Pays(p));
            Taxes = pR.taxes?.Select(pR => new Taxes(pR));
            CountReceipt = pR.receipt.count_p;
            CountReceiptRefaund = pR.receipt.count_m;
            InCash = pR.safe;
            MoneyIn = pR.money.FirstOrDefault(m => m.type == eTypePayRRO.Cash)?.sum_p ?? 0;
            MoneyOut = pR.money.FirstOrDefault(m => m.type == eTypePayRRO.Cash)?.sum_m ?? 0;
            DateReport = pR.dt.ToDateTime("dd-MM-yyyy HH:mm:ss");
            TextReport = pTextReport;

            if (pRRR.pf_text != null && pRRR.pf_text.Length > 0)
            {
                int pos = pRRR.pf_text.IndexOf("base64,");
                if (pos > 0)
                {
                    TextReport = pRRR.pf_text.Substring(pos + 7);
                    TextReport = win1251.GetString(Convert.FromBase64String(TextReport));
                }
            }           
        }

        public int NumberReport { get; set; }
        public long FiscalNumber { get; set; }
        /// <summary>
        /// По видам операцій (готівка, картка, інші)
        /// </summary>
        public IEnumerable<Pays> Pays { get; set; }
        public IEnumerable<Taxes> Taxes { get; set; }
        //public decimal Total { get; set; }

        /// <summary>
        /// Всього поверненя
        /// </summary>
        //public decimal RefaundTotal { get; set; }
        /// <summary>
        /// Службові внесення
        /// </summary>
        public decimal MoneyIn { get; set; }
        /// <summary>
        /// Службові Винесення
        /// </summary>
        public decimal MoneyOut { get; set; }

        public decimal CountReceipt { get; set; }
        public decimal CountReceiptRefaund { get; set; }
        //public decimal TotalTax { get; set; }
        /// <summary>
        /// Готівка в касі.
        /// </summary>
        public decimal InCash { get; set; }
        /// <summary>
        /// Текст звіта з фіскалки.
        /// </summary>
        public string TextReport { get; set; }

        public IEnumerable<BillCoin> BillCoins { get; set; }
        public DateTime DateReport { get; set; }

    }
    public class BillCoin
    {
        public decimal Denomination { get; set; }
        public decimal Quantity { get; set; }
    }

    public class Pays
    {
        public Pays() { }
        public Pays(ResponcePay pR)
        {
            TypePay = pR.type switch
            {
                eTypePayRRO.Cash => eTypePay.Cash,
                eTypePayRRO.Card => eTypePay.Card,
                eTypePayRRO.PostPay => eTypePay.Postpaid
            };
            Sum = pR.sum_p;
            SumRefund = pR.sum_p;
            RoundSumPlus = pR.round_pu;
            RoundSumMinus = pR.round_pd;
            RoundSumRefundPlus = pR.round_mu;
            RoundSumRefundMinus = pR.round_md;
        }
        public eTypePay TypePay { get; set; }
        public decimal Sum { get; set; }
        public decimal SumRefund { get; set; }
        public decimal RoundSumPlus { get; set; }
        public decimal RoundSumMinus { get; set; }
        public decimal RoundSumRefundPlus { get; set; }
        public decimal RoundSumRefundMinus { get; set; }
    }

    public class Taxes
    {
        public Taxes() { }
        public Taxes(ResponceTax pR)
        {
            TaxCode = pR.gr_code;
            TaxName = pR.tax_name;
            TaxPercent = pR.tax_percent;
            Sum = pR.base_sum_p;
            SumRefund = pR.base_sum_m;
            SumTax = pR.tax_sum_p;
            SumTaxRefund = pR.tax_sum_m;
            TaxNameEx = pR.ex_name;
            TaxPercentEx = pR.ex_percent;
            SumTaxEx = pR.ex_sum_p;
            SumTaxRefundEx = pR.ex_sum_m;
        }
        public decimal TaxCode { get; set; }
        public string TaxName { get; set; }
        public decimal TaxPercent { get; set; }
        public decimal Sum { get; set; }
        public decimal SumRefund { get; set; }
        public decimal SumTax { get; set; }
        public decimal SumTaxRefund { get; set; }
        public string TaxNameEx { get; set; }
        public decimal TaxPercentEx { get; set; }
        public decimal SumTaxEx { get; set; }
        public decimal SumTaxRefundEx { get; set; }        
    }
}
