using Front.Equipments;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelMID.Equipments.Vchasno
{
        public enum eTask
        {
            [Description("Відкриття зміни")]
            OpenShift = 0,
            [Description("Продаж")]
            Sale = 1,
            [Description("Повернення")]
            Refund = 2,
            [Description("MoneyIn")]
            MoneyIn = 3,
            [Description("MoneyOut")]
            MoneyOut = 4,
            [Description("Не фіскальний")]
            NoFiscalReceipt = 5,
            [Description("Примусове переведення в OffLine")]
            SetOffLine = 8,
            [Description("Х звіт")]
            XReport = 10,
            [Description("Z звіт")]
            ZReport = 11,
            [Description("Періодичний Z звіт")]
            NumberZReport = 12,
            [Description("Періодичний Z звіт")]
            PeriodZReport = 13,
            [Description("Видача готівки")]
            IssueOfCash = 14,
            [Description("Інформація про RRO")]
            DeviceInfo = 18,
            NumberFiscal = 20,
            NumberReceipt = 21,
            [Description("Копія чеку")]
            CopyReceipt = 22,
            [Description("Відкрити грошову скриньку")]
            OpenMoneyBox = 23

        }

        public enum eTypePayRRO
        {
            Cash = 0,
            Noncash = 1,
            Card = 2,
            /// <summary>
            /// Передплата
            /// </summary>
            Subscription = 3,
            /// <summary>
            /// Післяоплата
            /// </summary>
            PostPay = 4,
            Credit = 5,
            Certificate = 6


        }

        public enum TypeLine
        {
            Text = 0,
            Ean13 = 1,
            Code128 = 2,
            QR = 100
        }


        public class WaresRRO
        {
            public WaresRRO() { }
            public WaresRRO(ReceiptWares pRW, Rro pRro)
            {
                decimal discont = pRW.Price < pRW.PriceDealer ? Math.Round((pRW.PriceDealer - pRW.Price) * pRW.Quantity, 2) : 0;
                code = pRW.CodeWares.ToString();
                code1 = pRW.BarCode;
                if (pRW.IsUseCodeUKTZED)
                {
                    code2 = pRW.CodeUKTZED;
                }
                code_aa = pRW.GetExciseStamp;
                name = pRW.NameWares;
                cnt = pRW.Quantity;
                price = pRW.PriceEKKA; //PriceDealer;
                cost = pRW.SumEKKA; //Math.Round(pRW.Price * pRW.Quantity, 2, MidpointRounding.AwayFromZero) + discont;// - Math.Round(pRW.SumDiscount, 2);
                disc = pRW.SumDiscountEKKA;   //  pRW.SumTotalDiscount + discont; //Math.Round(pRW.SumDiscount, 2) + Math.Round(pRW.SumWallet, 2) 
                taxgrp = int.Parse(pRro.TaxGroup(pRW));
            }
            public string code { get; set; }
            public string code1 { get; set; }
            public string code2 { get; set; }
            public string code3 { get; set; }
            public string code_a { get; set; }
            public string[] code_aa { get; set; }
            public string name { get; set; }
            public decimal cnt { get; set; }
            public decimal price { get; set; }
            public decimal disc { get; set; }
            public decimal cost { get; set; }
            public int taxgrp { get; set; }
            public string comment { get; set; }
        }

        public class Lines
        {
            public string t { get; set; }
            public TypeLine qr_type { get; set; }
        }

        public class CardPay
        {
            public CardPay() { }
            public bool IsCorectSum(decimal pSum)
            {
                pSum = Math.Round(pSum, 2);
                int C = (int)pSum;
                decimal m = pSum - C;
                return m == 0 || m == 0.5m;
            }

            public CardPay(Payment pP)
            {
                sum = ((pP.TypePay == eTypePay.Cash || pP.TypePay == eTypePay.CashMachine) && pP.SumExt > pP.SumPay && IsCorectSum(pP.SumExt) ? pP.SumExt : pP.SumPay);
                paysys = pP.IssuerName;
                rrn = pP.CodeAuthorization;
                cardmask = pP.NumberCard;
                term_id = pP.NumberTerminal;
                bank_name = pP.Bank;
                bank_id = pP.MerchantID;
                auth_code = pP.NumberSlip;
                switch (pP.TypePay)
                {
                    case eTypePay.Card:
                        type = eTypePayRRO.Card; break;
                    case eTypePay.Postpaid:
                        type = eTypePayRRO.PostPay; break;
                    case eTypePay.Cash:
                    case eTypePay.CashMachine:
                        type = eTypePayRRO.Cash; break;

                    default:
                        break;
                }
            }
            public eTypePayRRO type { get; set; }
            public decimal sum { get; set; }
            public string paysys { get; set; }
            public string rrn { get; set; }
            public string cardmask { get; set; }
            public string term_id { get; set; }
            public string bank_id { get; set; }
            public string bank_name { get; set; }
            public string auth_code { get; set; }
        }

        public class PaysRRO : CardPay
        {
            public PaysRRO() { }
            public PaysRRO(Payment pP) : base(pP)
            {
                // if (pP.TypePay == eTypePay.Cash)
                //    change = pP.SumExt > pP.SumPay ? pP.SumExt - pP.SumPay : 0m;
            }

            public string currency { get; set; }
            public string comment { get; set; }
            public decimal change { get; set; }
            public decimal commission { get; set; }
        }

        public class CashPay : CardPay
        {
            public CashPay() { }
            public CashPay(Payment pP) : base(pP) { type = eTypePayRRO.Card; }
            public string comment_up { get; set; }
            public string comment_down { get; set; }
        }

        public class DashboardResponce
        {
            public IEnumerable<Devices> devices { get; set; }
            public int dfs_metr { get; set; }
            public int need_upd { get; set; }
            public string server_v { get; set; }
        }

        public class Devices
        {
            public string device { get; set; }
            public string dev_id { get; set; }
            public int prro_type { get; set; }
            public string fisid { get; set; }
            public string token { get; set; }
            public string signinfo { get; set; }
            public string shiftdt { get; set; }
            public int shiftterm { get; set; }
            public int prro_status { get; set; }
            public string prro_info { get; set; }
            public int offline_time1 { get; set; }
            public int offline_time2 { get; set; }
        }


        public class Responce<Ob>
        {
            public int ver { get { return 6; } }
            public string source { get; set; }
            public string device { get; set; }
            public string tag { get; set; }
            public string dt { get { return DateTime.Now.ToString("yyyyMMddHHmmssfff"); } }
            /// <summary>
            /// Код результату: 0 = ОК,>0 код помилки
            /// </summary>
            public int res { get; set; }
            public int res_action { get; set; }
            public string errortxt { get; set; }
            public IEnumerable<ResponceWarning> warnings;
            public int task { get; set; }
            public Ob info { get; set; }
            public string pf_text { get; set; }
            public string pf_image { get; set; }
            public string pf_pdf { get; set; }
        }

        public class ResponseInfo
        {
            public string dt { set; get; }
            public long fisid { set; get; }
            public int shift_link { set; get; }
            public string cashier { set; get; }
            public string devinfo { set; get; }
            public int vacant_off_nums { set; get; }
        }

        public class ResponceWarning
        {
            public int code { get; set; }
            public string wtxt { get; set; }
        }

        public class ResponceOpenShift : ResponseInfo
        {
            public string doccode { set; get; }
            public int dataid { set; get; }
        }

        public class ResponceReceipt : ResponseInfo
        {
            public string docno { set; get; }
            public string doccode { set; get; }
            public string qr { set; get; }
            public string cancelid { set; get; }
            public int isprint { set; get; }
            public PrintInfo printinfo { set; get; }
            public decimal safe { set; get; }
            public int dataid { set; get; }
        }

        public class ResponceReport : ResponseInfo
        {
            public string docno { set; get; }
            public int docno_from { set; get; }
            public int docno_to { set; get; }
            public string doccode { set; get; }
            public IEnumerable<ResponceTax> taxes { set; get; }
            public IEnumerable<ResponcePay> pays { set; get; }
            public IEnumerable<ResponcePay> money { set; get; }
            public Responcereceipt receipt { set; get; }
            public int isprint { set; get; }
            public decimal safe { set; get; }
            public IEnumerable<dynamic> reports { set; get; }
            public int dataid { set; get; }
        }

        public class ResponceTax
        {
            public int gr_code { set; get; }
            public decimal base_sum_p { set; get; }
            public decimal base_sum_m { set; get; }
            public string tax_name { set; get; }
            public decimal tax_percent { set; get; }
            public decimal tax_sum_p { set; get; }
            public decimal tax_sum_m { set; get; }
            public string ex_name { set; get; }
            public decimal ex_percent { set; get; }
            public decimal ex_sum_p { set; get; }
            public decimal ex_sum_m { set; get; }
        }

        public class ResponceTaxReceipt
        {
            public int gr_code { set; get; }
            public decimal base_sum { set; get; }
            public string tax_fname { set; get; }
            public string tax_name { set; get; }
            public decimal tax_percent { set; get; }
            public decimal tax_sum { set; get; }
            public string ex_name { set; get; }
            public decimal ex_percent { set; get; }
            public decimal ex_sum { set; get; }
        }

        public class ResponcePay
        {
            public eTypePayRRO type { set; get; }
            public string name { set; get; }
            public decimal sum_p { set; get; }
            public decimal sum_m { set; get; }
            public decimal round_pu { set; get; }
            public decimal round_pd { set; get; }
            public decimal round_mu { set; get; }
            public decimal round_md { set; get; }
        }

        public class Responcereceipt
        {
            public int count_p { set; get; }
            public int count_m { set; get; }
        }

        public class ResponseDeviceInfo : ResponseInfo
        {
            public int isFis { set; get; }
            public int shift_status { set; get; }
            public string shift_dt { set; get; }
            public int online_status { set; get; }
            public int sign_status { set; get; }
            public decimal safe { set; get; }
        }

        public class ResponseNumberFiscal : ResponseInfo
        {

        }

        public class NumberReceipt : ResponseInfo
        {
            public int last_receipt_no { set; get; }
            public int last_back_no { set; get; }
            public int last_z_no { set; get; }
        }

        public class PrintInfo
        {
            public string name { set; get; }
            public string shopname { set; get; }
            public string shopad { set; get; }
            public string vat_code { set; get; }
            public string fis_code { set; get; }
            public string comment_up { set; get; }
            public string comment_down { set; get; }
            public IEnumerable<FiscalWares> goods { set; get; }
            public decimal sum_0 { set; get; }
            public decimal sum_disc { set; get; }
            public decimal sum_receipt { set; get; }
            public decimal round { set; get; }
            public decimal change { set; get; }
            public decimal sum_topay { set; get; }
            public IEnumerable<FiscalPay> pays { set; get; }
            public IEnumerable<ResponceTaxReceipt> taxes { set; get; }
            public string fisn { set; get; }
            public string dt { set; get; }
            public string qr { set; get; }
            public bool isOffline { set; get; }
            public string mac { set; get; }
            public decimal fisid { set; get; }
            public string manuf { set; get; }
            public string cashier { set; get; }
        }

        public class FiscalWares
        {
            /// <summary>
            /// Найменування товару/послуги
            /// </summary>
            public string name { set; get; }

            /// <summary>
            /// Код 1 (ШК)
            /// </summary>
            public string code1 { set; get; }

            //Код 2 (УКТЗЕД)
            public string code2 { set; get; }

            /// <summary>
            /// Код 3 (ДКПП)
            /// </summary>
            public string code3 { set; get; }

            /// <summary>
            /// Код акцизної марки товару(як було передано на вході)
            /// </summary>
            public string code_a { set; get; }

            /// <summary>
            /// Коди акцизних марок товару, якщо їх дещо на одну позицію(як було передано на вході)
            /// </summary>
            public IEnumerable<string> code_aa { set; get; }

            /// <summary>
            /// Кількість
            /// </summary>
            public decimal cnt { set; get; }

            /// <summary>
            /// Ціна
            /// </summary>
            public decimal price { set; get; }

            /// <summary>
            /// Вартість
            /// </summary>
            public decimal cost { set; get; }

            /// <summary>
            /// Знижка сумова на рядок
            /// </summary>
            public decimal disc { set; get; }

            /// <summary>
            /// Податкова група(літерно)
            /// </summary>
            public string taxlit { set; get; }

            /// <summary>
            /// Коментар на рядок
            /// </summary>
            public string comment { set; get; }
        }

        public class FiscalPay
        {
            /// <summary>
            /// Вид оплати(текстом)
            /// </summary>
            public string type { set; get; }

            /// <summary>
            /// Сума оплати
            /// </summary>
            public decimal sum { set; get; }

            /// <summary>
            /// Додаткова інформація до оплати(решта/id карткової транзакції/...)
            /// </summary>
            public string info { set; get; }

            /// <summary>
            /// Коментар на рядок
            /// </summary>
            public string comment { set; get; }

            /// <summary>
            /// Назва платіжної системи(для оплати банківською карткою)
            /// </summary>
            public string paysys { set; get; }

            /// <summary>
            /// Код транзакції(для оплати банківською карткою)
            /// </summary>
            public string rrn { set; get; }

            /// <summary>
            /// Номер картки замаскований(для оплати банківською карткою)
            /// </summary>
            public string cardmask { set; get; }

            /// <summary>
            /// Валюта платежу(коротко)
            /// </summary>
            public string currency { set; get; }

            /// <summary>
            /// Код банківського термінала
            /// </summary>
            public string term_id { set; get; }

            /// <summary>
            /// Ідентифікатор еквайра/банку
            /// </summary>
            public string bank_id { set; get; }

            /// <summary>
            /// Код авторизації
            /// </summary>
            public string auth_code { set; get; }
            public decimal round { set; get; }
            public decimal change { set; get; }
        }
    }


