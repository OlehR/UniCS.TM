using Front.Equipments.Virtual;
using Microsoft.Extensions.Configuration;
using ModelMID;
using ModelMID.DB;
using ModelMID.Equipments.Vchasno;
using Newtonsoft.Json;
using SharedLib;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using Utils;
using static System.Windows.Forms.LinkLabel;

//using ModernExpo.SelfCheckout.Utils;

namespace Front.Equipments.Implementation
{
    public class pRRO_Vchasno : Rro
    {
        int TimeOut = 45000;
        Encoding win1251 = Encoding.GetEncoding("windows-1251");
        WDB_SQLite db = WDB_SQLite.GetInstance;
        string Url, Token, Device = "Test", PrinterName;
        bool IsOpenDrawerProgram { get => !string.IsNullOrEmpty(PrinterName) && Global.TypeWorkplaceCurrent == eTypeWorkplace.CashRegister; }
        public pRRO_Vchasno(Equipment pEquipment, IConfiguration pConfiguration, Microsoft.Extensions.Logging.ILoggerFactory pLoggerFactory = null, Action<StatusEquipment> pActionStatus = null) :
                base(pEquipment, pConfiguration, eModelEquipment.pRRO_Vchasno, pLoggerFactory, pActionStatus)
        {
            State = eStateEquipment.Init;
            try
            {
                Url = Configuration[$"{KeyPrefix}Url"];
                Token = Configuration[$"{KeyPrefix}Token"];
                Device = Configuration[$"{KeyPrefix}Device"];
                PrinterName = Configuration[$"{KeyPrefix}PrinterName"];

                var d = GetDeviceInfo2();
                IsOpenWorkDay = !string.IsNullOrEmpty(d?.info?.shift_dt);

                // DashboardResponce res= JsonConvert.DeserializeObject<DashboardResponce>(aa);
                //IsOpenWorkDay = !string.IsNullOrEmpty(res.devices.Where(r=>r.dev_id== "EE7CA036-C88B-44DA-8C82-511C56EEBB72").First().shiftdt);
                if (!IsOpenWorkDay)
                    OpenWorkDay();
                if (IsOpenWorkDay)
                {
                    SerialNumber = GetDeviceInfo2()?.info?.fisid.ToString();
                }
                State = eStateEquipment.On;
            }
            catch (Exception)
            {
                State = eStateEquipment.Error;
            }
        }

        override public bool OpenWorkDay()
        {
            string d;
            if (!DataSync.IsSync)
            {
                d = new ApiRRO(eTask.SetOffLine) { token = Token, device = Device }.ToJSON();
                var rr=RequestAsync($"{Url}", HttpMethod.Post, d, TimeOut, "application/json");
                FileLogger.WriteLogMessage(this, System.Reflection.MethodBase.GetCurrentMethod().Name, $"Перехід в OffLine=>{rr}");
            }
            if(Global.Settings.IsAutoOpenShiftRRO)
            {
                IsOpenWorkDay = true;
                return IsOpenWorkDay;
            }
            d = new ApiRRO(eTask.OpenShift) { token = Token, device = Device }.ToJSON();
            var r = RequestAsync($"{Url}", HttpMethod.Post, d, TimeOut, "application/json");
            Responce<ResponceOpenShift> Res = JsonConvert.DeserializeObject<Responce<ResponceOpenShift>>(r);
            IsOpenWorkDay = Res.res == 0;
            return IsOpenWorkDay;
        }

        override public LogRRO PrintReceipt(Receipt pR)
        {
            List<LogRRO> res = null;
            Responce<ResponceReceipt> Res = null;
            string r = null;
            if (!IsOpenWorkDay) OpenWorkDay();
            if (!IsOpenWorkDay) return new LogRRO(pR) { CodeError = -1, Error = "Не вдалось відкрити зміну" };

            //var c = pR.Payment?.Where(el => el.TypePay == eTypePay.IssueOfCash);
            var RealPay = pR.Payment?.Where(el => el.TypePay == eTypePay.Card || el.TypePay == eTypePay.Cash || el.TypePay == eTypePay.Wallet || el.TypePay == eTypePay.CashMachine || el.TypePay == eTypePay.Postpaid);
            if (RealPay?.Any() == true)
            {
                //pR.Payment = RealPay;
                ApiRRO d = new(pR, this) { token = Token, device = Device, tag = pR.NumberReceiptRRO };
                string dd = d.ToJSON();
                r = RequestAsync($"{Url}", HttpMethod.Post, dd, TimeOut, "application/json");
                FileLogger.WriteLogMessage(this, System.Reflection.MethodBase.GetCurrentMethod().Name, $"{dd} =>{r}");
                Res = JsonConvert.DeserializeObject<Responce<ResponceReceipt>>(r);
                GetFiscalInfo(pR, Res);
            }
           

            if (Res?.info?.printinfo != null && (Res.info.printinfo.sum_receipt != 0 || Res.info.printinfo.round != 0))
                try
                {
                    var pay = new Payment(pR) { IsSuccess = true, TypePay = eTypePay.FiscalInfo, SumPay = Res.info.printinfo.sum_receipt, SumExt = Res.info.printinfo.round, PosAddAmount = Res.info.printinfo.pays?.FirstOrDefault()?.change ?? 0 };
                    pR.Payment = pR.Payment == null ? new List<Payment>() { pay } : pR.Payment.Append<Payment>(pay);
                    db.ReplacePayment(pay, true);
                }
                catch (Exception e)
                {
                    FileLogger.WriteLogMessage(this, System.Reflection.MethodBase.GetCurrentMethod().Name, e);
                }
            if (IsOpenDrawerProgram)
                OpenMoneyBox();
            return GetLogRRO(pR, Res, pR.TypeReceipt == eTypeReceipt.Sale ? eTypeOperation.Sale : eTypeOperation.Refund, Res?.info?.printinfo?.sum_topay ?? 0m,0, pR.GetTypePay, pJSON: r);

        }

        public override LogRRO IssueOfCash(Receipt pR)
        {
            string r=null;
            Responce<ResponceReceipt> Res = null;
            if (pR.IssueOfCash != null) //&& Res!=null && Res.res==0
            {
                pR.Wares = null;
                ApiRRO d = new(pR, this, true) { token = Token, device = Device, tag = pR.NumberReceiptRRO + "_IC" };
                string dd = d.ToJSON();
                r = RequestAsync($"{Url}", HttpMethod.Post, dd, TimeOut, "application/json");
                Res = JsonConvert.DeserializeObject<Responce<ResponceReceipt>>(r);
            }
            return GetLogRRO(pR, Res, eTypeOperation.IssueOfCash, Res?.info?.printinfo?.sum_topay ?? 0m, pJSON: r);
        }

        public override LogRRO PrintCopyReceipt(int parNCopy = 1)
        {
            ApiRRO d = new(eTask.CopyReceipt) { token = Token, device = Device };
            string dd = d.ToJSON();
            var r = RequestAsync($"{Url}", HttpMethod.Post, dd, TimeOut, "application/json");
            Responce<ResponceReceipt> Res = JsonConvert.DeserializeObject<Responce<ResponceReceipt>>(r);

            return GetLogRRO(new IdReceipt() { IdWorkplace = Global.IdWorkPlace, CodePeriod = Global.GetCodePeriod() }, Res, eTypeOperation.CopyReceipt, Res?.info?.printinfo?.sum_topay ?? 0m, pJSON: r);
        }

        override public LogRRO PrintNoFiscalReceipt(IEnumerable<string> pR)
        {
            ApiRRO d = new()
            {
                token = Token,
                device = Device,
                fiscal = new(eTask.NoFiscalReceipt)
                { lines = pR.Select(el => new Lines() { t = el.StartsWith("QR=>") ? el.Substring(4) : el, qr_type = el.StartsWith("QR=>") ? TypeLine.QR : TypeLine.Text }) }
            };

            string dd = d.ToJSON();
            var r = RequestAsync($"{Url}", HttpMethod.Post, dd, TimeOut, "application/json");

            var Res = JsonConvert.DeserializeObject<Responce<ResponceReceipt>>(r);
            if (IsOpenDrawerProgram)
                OpenMoneyBox();
            return GetLogRRO(new IdReceipt() { CodePeriod = Global.GetCodePeriod(), IdWorkplace = Global.IdWorkPlace }, Res, eTypeOperation.NoFiscalReceipt, pJSON: r);

        }

        override public LogRRO PrintZ(IdReceipt pIdR)
        {
            var res = PrintXZ(pIdR, true);
            if (res != null && res.CodeError == 0)
                IsOpenWorkDay = false;
            if (IsOpenDrawerProgram)
                OpenMoneyBox();
            return res;
        }

        override public LogRRO PrintX(IdReceipt pIdR)
        {
            if (IsOpenDrawerProgram)
                OpenMoneyBox();
            return PrintXZ(pIdR, false);
        }

        LogRRO PrintXZ(IdReceipt pIdR, bool IsZ)
        {
            ApiRRO d = new(IsZ ? eTask.ZReport : eTask.XReport) { token = Token, device = Device };
            string dd = d.ToJSON();
            var r = RequestAsync($"{Url}", HttpMethod.Post, dd, TimeOut, "application/json");
            Responce<ResponceReport> Res = JsonConvert.DeserializeObject<Responce<ResponceReport>>(r);
            decimal Sum = Res?.info?.pays?.Sum(el => el.sum_p + el.round_pu - el.round_pd) ?? 0;
            decimal SumRefund = Res?.info?.pays?.Sum(el => el.sum_m + el.round_mu - el.round_md) ?? 0;
            if (IsOpenDrawerProgram)
                OpenMoneyBox();
            return GetLogRRO<ResponceReport>(pIdR, Res, IsZ ? eTypeOperation.ZReport : eTypeOperation.XReport, Sum, SumRefund, pJSON: r);
        }

        override public bool PeriodZReport(IdReceipt pIdR, DateTime pBegin, DateTime pEnd, bool IsFull = true)
        {
            ApiRRO d = new(eTask.PeriodZReport) { token = Token, device = Device };
            d.fiscal.dt_from = pBegin.Date.ToString("yyyyMMdd");
            d.fiscal.dt_to = pEnd.Date.ToString("yyyyMMdd");
            string dd = d.ToJSON();
            var r = RequestAsync($"{Url}", HttpMethod.Post, dd, TimeOut, "application/json");
            Responce<ResponceReport> Res = JsonConvert.DeserializeObject<Responce<ResponceReport>>(r);
            return true;// GetLogRRO<ResponceReport>(new IdReceipt() { CodePeriod = Global.GetCodePeriod(), IdWorkplace = Global.IdWorkPlace }, Res,eTypeOperation.PeriodZReport);
        }

        /// <summary>
        /// Внесення/Винесення коштів коштів. pSum>0 - внесення
        /// </summary>
        /// <param name="pSum"></param>
        /// <returns></returns>
        override public LogRRO MoveMoney(decimal pSum, IdReceipt pIdR)
        {
            ApiRRO d = new(pSum > 0 ? eTask.MoneyIn : eTask.MoneyOut) { token = Token, device = Device };
            d.fiscal.receipt = new();
            d.fiscal.cash = new() { sum = Math.Abs(pSum), type = eTypePayRRO.Cash };
            string dd = d.ToJSON();
            var r = RequestAsync($"{Url}", HttpMethod.Post, dd, TimeOut, "application/json");
            Responce<ResponceReport> Res = JsonConvert.DeserializeObject<Responce<ResponceReport>>(r);
            if (IsOpenDrawerProgram)
                OpenMoneyBox();
            return GetLogRRO(pIdR, Res, pSum > 0 ? eTypeOperation.MoneyIn : eTypeOperation.MoneyIn, pSum,pJSON: r);
        }

        override public StatusEquipment TestDevice()
        {
            try
            {
                var res = GetDeviceInfo2();
                State = eStateEquipment.On;
            }
            catch (Exception e)
            {
                State = eStateEquipment.Error;
                return new StatusEquipment(eModelEquipment.pRRO_Vchasno, State, e.Message);
            }
            return new StatusEquipment(eModelEquipment.pRRO_Vchasno, State);
        }

        override public string GetDeviceInfo()
        {
            //int ind = Url.IndexOf(@"/dm");
            //string url = ind > 0 ?Url.Substring(0,ind+3) : Url;
            //var r = RequestAsync($"{url}/vchasno-kasa/api/v1/dashboard", HttpMethod.Get, null, TimeOut, "application/json");

            var r = GetDeviceInfo2().ToJSON();
            return $"IdWorkplacePay=>{IdWorkplacePay}{Environment.NewLine}Url=>{Url}{Environment.NewLine}{r}";
        }

        public override decimal GetSumInCash(IdReceipt pIdR)
        {
            var r = GetDeviceInfo2();
            return r.info?.safe ?? -1m;
        }

        LogRRO GetLogRRO<Ob>(IdReceipt pIdR, Responce<Ob> pR, eTypeOperation pTypeOperation, decimal pSum = 0m, decimal pRefund = 0m, eTypePay pTypePay=eTypePay.None, string pJSON = null)
        {
            var aa = pR.info as ResponseInfo;
            var rr = pR.info as ResponceReceipt;
            string TextReceipt = null;
            if (pR.pf_text != null && pR.pf_text.Length > 0)
            {
                int pos = pR.pf_text.IndexOf("base64,");
                if (pos > 0)
                {
                    TextReceipt = pR.pf_text.Substring(pos + 7);
                    TextReceipt = win1251.GetString(Convert.FromBase64String(TextReceipt));
                }
            }
            var Res = new LogRRO(pIdR)
            {              
                TypeOperation = pTypeOperation,
                TypeRRO = "pRRO_Vchasno",
                FiscalNumber = rr?.doccode,
                Error = pR.errortxt,
                CodeError = pR.res,
                TextReceipt = TextReceipt,
                JSON = pJSON ?? pR.ToJSON(),
                SUM = pSum,
                SumRefund = pRefund,
                TypePay= pTypePay
            };
            return Res;
        }

        Responce<ResponseDeviceInfo> GetDeviceInfo2()
        {
            ApiRRO d = new(eTask.DeviceInfo) { token = Token, device = Device };
            string dd = d.ToJSON();
            var r = RequestAsync($"{Url}", HttpMethod.Post, dd, TimeOut, "application/json");
            Responce<ResponseDeviceInfo> Res = JsonConvert.DeserializeObject<Responce<ResponseDeviceInfo>>(r);
            return Res;
        }

        static public string RequestAsync(string parUrl, HttpMethod pMethod, string pBody = null, int pWait = 5000, string pContex = "application/json;charset=UTF-8", AuthenticationHeaderValue pAuthentication = null)
        {
            string res = null;
            HttpClient client = new HttpClient();
            client.Timeout = TimeSpan.FromMilliseconds(pWait);

            if (pAuthentication != null)
                client.DefaultRequestHeaders.Authorization = pAuthentication;
            HttpRequestMessage requestMessage = new HttpRequestMessage(pMethod, parUrl);
            if (!string.IsNullOrEmpty(pBody))
                requestMessage.Content = new StringContent(pBody, Encoding.UTF8, pContex);

            var response = client.SendAsync(requestMessage).Result;

            if (response.IsSuccessStatusCode)
            {
                res = response.Content.ReadAsStringAsync().Result;
            }
            else
            {
                return null;
            }
            return res;
        }

        override public decimal SumReceiptFiscal(Receipt pR)
        {
            decimal sum = 0;
            if (pR != null && pR.Wares != null && pR.Wares.Any())
                sum = pR.Wares.Where(el => el.IdWorkplacePay == pR.IdWorkplacePay || pR.IdWorkplacePay == 0).
                        Sum(el => Math.Round(el.Price * el.Quantity, 2, MidpointRounding.AwayFromZero) - el.SumTotalDiscount);
            return sum;
        }

        public override void GetFiscalInfo(Receipt pR, object pRes)
        {
            Responce<ResponceReceipt> Res = pRes as Responce<ResponceReceipt>;
            if (Res != null && Res.info != null && Res.info.printinfo != null)
            {
                string QR = null;
                var QRs = Res.info.printinfo.qr?.Split(";");
                if (QRs.Length >= 4)
                {
                    try
                    {
                        QR = QRs[0]?.Split("MAC:")[1] + Environment.NewLine + QRs[3]?.Split(":")[1] + Environment.NewLine +
                            QRs[2]?.Split(":")[1] + Environment.NewLine + QRs[1]?.Split(":")[1];
                    }
                    catch (Exception) { QR = Res.info.printinfo.qr; }
                }

                foreach (var el in Res.info.printinfo.goods)
                {
                    try
                    {
                        var ww = pR._Wares.Where(w => w.NameWares.Equals(el.name))?.First();
                        if (ww != null) ww.VatChar = el.taxlit;
                    }
                    catch (Exception) { }
                    ;
                }
                var DT = Res.info.printinfo.dt.ToDateTime("d-M-yyyy HH:mm:ss");
                pR.Fiscals.Add(pR.IdWorkplacePay, new Fiscal()
                {
                    IdWorkplacePay = pR.IdWorkplacePay,
                    QR = QR,
                    Sum = Res.info.printinfo.sum_topay,
                    SumRest = Res.info.printinfo.round,
                    Id = Res.info.printinfo.fisid.ToString(),
                    Number = Res.info.printinfo.fisn,
                    Head = $"{Res.info.printinfo?.name}{Environment.NewLine}{Res.info.printinfo?.shopad}{Environment.NewLine}ПН {Res.info.printinfo?.fis_code}",
                    Taxes = Res.info.printinfo.taxes?.Select(el => new TaxResult() { Name = el.tax_fname, Sum = el.tax_sum, IdWorkplacePay = pR.IdWorkplacePay }),
                    DT = DT
                });
            }
            ;
        }

        override public bool PutToDisplay(string ptext, int pLine) { return true; }
        public override bool OpenMoneyBox(int pTime = 15)
        {
            string dd = @"{ ""ver"": 6, ""source"": """", ""device"": """ + (PrinterName ?? "SAM4S") + @""", ""type"": 2, ""doc"": {""opendrawer"": 1}}";
            var r = RequestAsync($"{Url}", HttpMethod.Post, dd, TimeOut, "application/json");
            return true;
        }
    }



    class ApiRRO
    {
        public ApiRRO() { }
        public ApiRRO(eTask pTask)
        {
            fiscal = new FiscalRRO(pTask);
        }

        public ApiRRO(Receipt pR, Rro pRro, bool pIsIssueOfCash = false)
        {
            if (pR != null)
            {
                fiscal = new FiscalRRO(pR, pRro, pIsIssueOfCash);
            }
        }
        public int ver { get { return 6; } }
        public string source { get; set; }
        public string device { get; set; }
        public string tag { get; set; }
        public string dt { get { return DateTime.Now.ToString("yyyyMMddHHmmssfff"); } }
        public string token { get; set; }
        public int need_pf_img { get; set; }
        public int need_pf_pdf { get; set; }
        public int need_pf_txt { get; set; } = 2;
        public int type { get; set; } = 1;
        public FiscalRRO fiscal { get; set; }
    }

    class FiscalRRO
    {
        public FiscalRRO() { }
        public FiscalRRO(eTask pT) { task = pT; }
        public FiscalRRO(Receipt pR, Rro pRro, bool pIsIssueOfCash = false)
        {
            if (pR != null)
            {
                task = pR.TypeReceipt == eTypeReceipt.Sale ? eTask.Sale : eTask.Refund;
                if (pIsIssueOfCash)
                {
                    task = eTask.IssueOfCash;
                    cash = new CashPay(pR.IssueOfCash);
                }
                else
                    receipt = new ReciptRRO(pR, pRro);
                cashier = pR.NameCashier;
            }
        }
        public eTask task { get; set; }
        public string cashier { get; set; }
        public ReciptRRO receipt { get; set; }
        /// <summary>
        /// Видача готівки
        /// </summary>
        public CashPay cash { get; set; }
        public int n_from { get; set; }
        public int n_to { get; set; }
        public string dt_from { get; set; }
        public string dt_to { get; set; }
        public IEnumerable<Lines> lines { get; set; }
    }

    class ReciptRRO
    {
        public ReciptRRO() { }
        public ReciptRRO(Receipt pR, Rro pRro)
        {
            if (pR != null)
            {
                rows = pR.GetParserWaresReceipt(true, false)?.Select(el => new WaresRRO(el, pRro));
                pays = pR.Payment?.Where(el => el.TypePay == eTypePay.Cash || el.TypePay == eTypePay.CashMachine || el.TypePay == eTypePay.Card || el.TypePay == eTypePay.Postpaid).Select(el => new PaysRRO(el));
                comment_up = String.Join('\n', pR.ReceiptComments);
                if (pR.Footer?.Any() == true)
                    comment_down = String.Join('\n', pR.Footer);
                sum = rows.Sum(el => el.cost - el.disc); //pR.Wares?.Sum(el => Math.Round(el.Price * el.Quantity, 2, MidpointRounding.AwayFromZero) - el.SumTotalDiscount) ?? 0m; ;
                not_check_safe = true;
                if (pR.TypeReceipt == eTypeReceipt.Refund) //Можливо варто перевести на рівень вище.
                {
                    BL Bl = BL.GetBL;
                    var e = Bl.GetReceiptHead(pR.RefundId);
                    if (e != null)
                    {
                        purchase_receipt_fisn = e.NumberReceipt;
                        purchase_rro_fisn = pRro.SerialNumber;
                    }
                }
            }
        }
        public decimal sum { get; set; }
        public bool autoround { get { return true; } }
        //public decimal round { get { return Math.Abs(-sum + (pays?.Sum(r => r.sum) ?? 0m)) < 0.1m ? -sum + pays?.Sum(r => r.sum) ?? 0m : 0m; } }
        public string purchase_receipt_fisn { get; set; }
        public string purchase_rro_fisn { get; set; }
        public string comment_up { get; set; }
        public string comment_down { get; set; }
        public IEnumerable<WaresRRO> rows { get; set; }
        public IEnumerable<PaysRRO> pays { get; set; }

        public Cash cash { get; set; }
        public bool not_check_safe { get; set; }
    }
    class Cash
    {
        public eTypePayRRO type { get; set; }
        public decimal sum { get; set; }
    }

}
