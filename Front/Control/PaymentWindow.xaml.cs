using Front.Equipments;
using Utils;
using ModelMID;
using SharedLib;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Security.Policy;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using ModernExpo.SelfCheckout.Utils;
using Front.Models;
using ModernExpo.SelfCheckout.Entities.Models.Terminal;
using Microsoft.Extensions.Logging.Abstractions;

namespace Front.Control
{
    public partial class PaymentWindow : UserControl, INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        /// <summary>
        /// Введена касиром сума готівки
        /// </summary>
        public string ChangeSumPaymant { get; set; } = "";
        public decimal ChangeSumPaymantDecimal { get { decimal res = 0; decimal.TryParse(ChangeSumPaymant, out res); return res; } }

        decimal MoneySum;
        public decimal SumCashDisbursement { get; set; } = 0;
        public decimal SumMaxWallet { get; set; } = 0;
        /// <summary>
        /// Чи можна скористатись бонусами (Є достатньо бонусів)
        /// </summary>
        public bool IsPaymentBonuses { get; set; } = true;
        public bool IsManagement => Global.Settings.IsManagement;
        public bool IsManagementCard => Global.Settings.IsManagementCard;
        public bool IsPostpaid => Global.Settings.IsPostpaid;
        public bool IsUseСertificate => MW?.Client?.IsСertificate == true;
        public bool EnteringPriceManually { get; set; } = false;
        decimal _SumUseWallet = 0;
        public string TypeReturn { get; set; }
        public decimal SumUseWallet // скільки списуємо з гаманця
        {
            get { return _SumUseWallet; }
            set
            {
                _SumUseWallet = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SumUseWalletUp)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SumUseWalletDown)));

                //RoundSum.Text = (Math.Round(SumUseWalletUp, 2)).ToString();
                //RoundSumDown.Text = (Math.Round(SumUseWalletDown, 2)).ToString();
            }
        }
        public decimal SumUseWalletUp { get { return SumUseWallet > 0 ? SumUseWallet : 0; } }
        public decimal SumUseWalletDown { get { return SumUseWallet < 0 ? -SumUseWallet : 0; } }
        public Receipt curReceipt { get { return MW?.curReceipt; } }
        /// <summary>
        /// Решта яку потрібно видати клієнту 
        /// </summary>
        public decimal RestMoney => ChangeSumPaymantDecimal >= 0 ? Math.Round((ChangeSumPaymantDecimal - Convert.ToDecimal(MoneySumToRound)), 2) : 0;
                
        public bool IsCashPayment
        {
            get
            {
                if (SumCashDisbursement > 0)
                {
                    ChangeSumPaymant = MoneySumToRound.ToString();
                    return false;
                }
                else
                    return RestMoney >= 0 ? true : false;
            }
        }

        public decimal MoneySumToRound { get; set; }
        /// <summary>
        /// Доступна сума кешбеку для оплати
        /// </summary>
        public decimal CashBackMoneySum { get; set; }
        /// <summary>
        /// Чи доступна оплата кешбеком.
        /// </summary>
        public bool IsCashBackPay => CashBackMoneySum > 0 && Global.IdWorkPlaces.Count() == 1;

        MainWindow MW;

        public bool IsRounding
        {
            get
            {
                if (SumCashDisbursement > 0)
                    return false;
                if (MW.Client.IsNotNull())
                {
                    return true;
                }
                return false;
            }
        }

        public PaymentWindow()
        {
            InitializeComponent();
        }
        /// <summary>
        /// Запускається при прорисовці вікна (Початкові налаштування)
        /// </summary>
        public void UpdatePaymentWindow()
        {
            if (MW.curReceipt?.RefundId != null)
                MW.curReceipt.Payment = MW.Bl.GetPayment(MW.curReceipt.RefundId);
            if (MW.curReceipt.Payment.Count() > 0)
                RefreshTypePayment();


            MoneySum = MW.MoneySum;
            ChangeSumPaymant = MoneySum.ToString(); //вікно де змінюється сума округлення і т.д.
            SumMaxWallet = (MW.curReceipt?.MaxSumWallet < MW.Client?.Wallet ? MW.curReceipt?.MaxSumWallet : MW.Client?.Wallet) ?? 0; //максмсальна сума списання з гаманця
            IsPaymentBonuses = MW.Client != null && MW.Client?.SumMoneyBonus >= MoneySum && MW.curReceipt.IsOnlyOrdinary; // оплата бонусами
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsRounding))); // вертає тру якщо є юзер і впливає на панель з можливою знижкою по гаманцю і на кнопки округлення
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SumMaxWallet)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsPaymentBonuses)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsManagement)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsUseСertificate)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsPostpaid)));

            Rounding();
        }
        void RefreshTypePayment()
        {
            TypeReturn = "";
            if (MW.curReceipt.Payment.Any(x => x.TypePay == eTypePay.Cash))
            {
                TypeReturn = eTypePay.Cash.ToString();
            }
            else if (MW.curReceipt.Payment.Any(x => x.TypePay == eTypePay.Postpaid))
            {
                TypeReturn = eTypePay.Postpaid.ToString();
            }
            else
            {
                BankTerminal bank1, bank2;
                bank1 = MW.EF?.BankTerminal1;

                if (MW.curReceipt.Payment.First().CodeBank == bank1.CodeBank)
                    TypeReturn = "FirstTerminal";
                if (MW.EF?.BankTerminal2 != null)
                {
                    bank2 = MW.EF?.BankTerminal2;
                    if (MW.curReceipt.Payment.First().CodeBank == bank2.CodeBank)
                        TypeReturn = "SecondTerminal";
                }
                if (MW?.curReceipt?.Payment?.Any(el => el.IsCashBack) ?? false)
                {
                    TypeReturn = "CashBackPay";
                }
            }
            if (string.IsNullOrEmpty(TypeReturn))
                TypeReturn = "AllPayments";

        }
        public void Init(MainWindow pMW) { MW = pMW; }

        public void TransferAmounts(decimal pMoneySum, decimal pSumCashBack)
        {

            MW.IsCashBackPay = false;
            MoneySumToRound = pMoneySum;
            CashBackMoneySum = pSumCashBack;
            SumCashDisbursement = 0;           
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsCashBackPay)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(MoneySumToRound)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CashBackMoneySum)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SumCashDisbursement)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsCashPayment)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ChangeSumPaymant)));

            EnteringPriceManually = false;

            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(RestMoney)));

        }
        private void ChangeSumPaymentButton(object sender, RoutedEventArgs e)
        {
            Button btn = sender as Button;
            if (!EnteringPriceManually)
            {
                ChangeSumPaymant = "0";
                EnteringPriceManually = true;
            }
            switch (btn.Content)
            {
                case "C":
                    ChangeSumPaymant = "0";
                    //if (ChangeSumPaymant.Length <= 1)// якщо видаляють всю суму тоді виводимо 0
                    //{
                    //    ChangeSumPaymant = "0";
                    //    break;
                    //}
                    //else
                    //    ChangeSumPaymant = ChangeSumPaymant.Remove(ChangeSumPaymant.Length - 1);//видаляємо останній елемент
                    break;

                case ",":
                    if (ChangeSumPaymant.IndexOf(",") != -1) // можна поставити лише 1 кому
                    {
                        break;
                    }
                    ChangeSumPaymant += btn.Content;
                    break;
                case "0":
                    if (ChangeSumPaymant.StartsWith("0")) //заборона вводу купи нулів на початку
                    {
                        break;
                    }
                    ChangeSumPaymant += btn.Content;
                    break;
                default:
                    if (ChangeSumPaymant.StartsWith("0") && !ChangeSumPaymant.StartsWith("0,"))
                    {
                        ChangeSumPaymant = btn.Content.ToString();
                        break;
                    }
                    ChangeSumPaymant += btn.Content;
                    break;

            }
            //MoneySumPayTextBox.Text = ChangeSumPaymant;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("IsCashPayment"));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("ChangeSumPaymant"));

        }

        private void F5Button(object sender, RoutedEventArgs e)
        {
            TerminalPaymentInfo terminalPaymentInfo = new TerminalPaymentInfo(this);
            if (terminalPaymentInfo.ShowDialog() == true)
            {
                var Res = terminalPaymentInfo.enteredDataFromTerminal;
                Res.SetIdReceipt(curReceipt);
                SetManualPay(terminalPaymentInfo.enteredDataFromTerminal);
                //отримуємо введені дані
                //ShowErrorMessage(terminalPaymentInfo.enteredDataFromTerminal.AuthorizationCode);
                //                MessageBox.Show(terminalPaymentInfo.enteredDataFromTerminal.AuthorizationCode);//як приклад
            }
        }
        public void SetManualPay(Payment pPay)
        {
            pPay.SumPay = pPay.PosPaid = curReceipt.SumTotal;
            MW?.Bl.db.ReplacePayment(pPay);

            curReceipt.StateReceipt = eStateReceipt.Pay;
            curReceipt.CodeCreditCard = pPay.NumberCard;
            curReceipt.NumberReceiptPOS = pPay.NumberReceipt;
            //curReceipt.SumCreditCard = pPay.SumPay;
            MW?.Bl.db.ReplaceReceipt(curReceipt);
            curReceipt.Payment = [pPay];
        }

        private void _Cancel(object sender, RoutedEventArgs e)
        {
            ChangeSumPaymant = "0";
            CancelCashDisbursement();
            MW.SetStateView(eStateMainWindows.WaitInput);
        }

        private void _ButtonPaymentBank(object sender, RoutedEventArgs e)
        {
            Rounding();
            var btn = sender as Button;
            if (btn != null)
            {
                var bank = btn.CommandParameter as BankTerminal;
                MW?.EF.SetBankTerminal(bank);
            }
            var task = Task.Run(() => MW.Blf.PrintAndCloseReceipt(null, eTypePay.Card, 0, SumCashDisbursement));
            MW.GiveRest = 0;
        }

        /// <summary>
        /// Допустима кількість платежів для оплати частинами / миттєвої розстрочки (точні межі залежать від договору з банком)
        /// </summary>
        const int MinAmountOfParts = 2, MaxAmountOfParts = 24;

        /// <summary>
        /// Чи є підключений термінал з підтримкою оплати частинами / миттєвої розстрочки (для видимості кнопок)
        /// </summary>
        public bool IsInstallment => Global.Settings.IsInstallment; // MW?.EF?.GetBankTerminal?.Any(el => el.IsInstallment) == true;

        /// <summary>
        /// Кнопка "Оплата частинами" / "Миттєва розстрочка". Тип сервісу в Tag кнопки: "PayByParts" або "InstantInstallment".
        /// Продаж - запитує кількість платежів і проводить оплату; чек повернення - повертає тим сервісом, яким був оплачений чек.
        /// </summary>
        private void _ButtonPaymentInstallment(object sender, RoutedEventArgs e)
        {
            if (!Enum.TryParse((sender as Button)?.Tag as string, out eTypeInstallment TypeInstallment) || TypeInstallment == eTypeInstallment.None)
                return;
            Rounding();
            MW.GiveRest = 0;
            if (curReceipt?.TypeReceipt == eTypeReceipt.Refund)
            {
                // Тип сервісу і номер договору беруться з оплати чека, який повертається
                Task.Run(() => MW.Blf.PrintAndCloseReceipt(null, eTypePay.Card));
                return;
            }

            PaymentWindowUC_NumericPad.Desciption = $"Введіть кількість платежів (від {MinAmountOfParts} до {MaxAmountOfParts})";
            PaymentWindowUC_NumericPad.ValidationMask = "";
            PaymentWindowUC_NumericPad.Result = "";
            PaymentWindowUC_NumericPad.IsEnableComma = false;
            PaymentWindow_NumericPad.Visibility = Visibility.Visible;
            BackgroundPayment.Visibility = Visibility.Visible;
            PaymentWindowUC_NumericPad.CallBackResult = (string result) =>
            {
                BackgroundPayment.Visibility = Visibility.Collapsed;
                if (string.IsNullOrWhiteSpace(result))
                    return;
                if (!int.TryParse(result, out int AmountOfParts) || AmountOfParts < MinAmountOfParts || AmountOfParts > MaxAmountOfParts)
                {
                    MW.CustomMessage.Show($"Кількість платежів повинна бути від {MinAmountOfParts} до {MaxAmountOfParts}", "Помилка!", eTypeMessage.Error);
                    return;
                }
                Task.Run(() => MW.Blf.PrintAndCloseReceipt(null, eTypePay.Card, 0, 0, 0, 0, false, TypeInstallment, AmountOfParts));
            };
        }

        private void _ButtonPaymentCash(object sender, RoutedEventArgs e)
        {
            FileLogger.WriteLogMessage(this, "_ButtonPaymentCash", $"MoneySum =>{MoneySum} MoneySumToRound=>{MoneySumToRound} MoneySum => {MoneySum} ChangeSumPaymantDecimal=>{ChangeSumPaymantDecimal} RestMoney=>{RestMoney} ");
            //MW.PaymentWindowKSO_UC.EquipmentStatusInPayment.Text = "";
            MW.EquipmentInfo = string.Empty;
            MW.GiveRest = (double)RestMoney;
            var task = Task.Run(() => MW.Blf.PrintAndCloseReceipt(null, eTypePay.Cash, ChangeSumPaymantDecimal, 0, -SumUseWallet));
        }

        private void CancelCashDisbursementButton(object sender, RoutedEventArgs e)
        {
            CancelCashDisbursement();
        }
        private void CancelCashDisbursement()
        {
            SumCashDisbursement = 0;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("IsCashPayment"));
        }

        private void CashDisbursement(object sender, RoutedEventArgs e)
        {
            IdReceipt IdR = new() { CodePeriod = MW.curReceipt.CodePeriod, IdWorkplacePay = Global.IdWorkPlace };
            decimal SumCash = MW.EF.GetSumInCash(IdR);// Bl.db.GetSumCash(IdR);
            PaymentWindowUC_NumericPad.Desciption = $"Введіть суму видачі. В касі {SumCash}₴";
            PaymentWindowUC_NumericPad.ValidationMask = "";
            PaymentWindowUC_NumericPad.Result = "";
            PaymentWindowUC_NumericPad.CallBackResult = (string result) =>
            {

                if (!string.IsNullOrEmpty(result))
                {
                    var res = Convert.ToDecimal(result);
                    if (res >= Global.Settings.SumDisbursementMin && res <= Global.Settings.SumDisbursementMax)
                        if (SumCash >= res)
                            SumCashDisbursement = res;
                        else
                            MW.CustomMessage.Show($"Недостатня кількість готівки в касі! Максимальна сума видачі {SumCash}₴", "Помилка!", eTypeMessage.Error);
                    //MW.ShowErrorMessage($"Недостатня кількість готівки в касі! Максимальна сума видачі {SumCash}₴");

                    else
                        MW.CustomMessage.Show($"Сума видачі готівки повинна бути більша за {Global.Settings.SumDisbursementMin}₴ і меньше за {Global.Settings.SumDisbursementMax}₴", "Помилка!", eTypeMessage.Error);
                    //MW.ShowErrorMessage($"Сума видачі готівки повинна бути більша за {Global.Settings.SumDisbursementMin}₴ і меньше за {Global.Settings.SumDisbursementMax}₴");

                }
                BackgroundPayment.Visibility = Visibility.Collapsed;
            };
            BackgroundPayment.Visibility = Visibility.Visible;
            PaymentWindow_NumericPad.Visibility = Visibility.Visible;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("IsCashPayment"));
            Rounding();
        }


        /// <summary>
        /// Заокруглення суми вгору до кратного pPrecision (різниця відкладається в гаманець)
        /// </summary>
        public decimal RoundingUpPrice(decimal pPrice, decimal pPrecision)
        {
            MoneySumToRound = Math.Ceiling(pPrice / pPrecision) * pPrecision;
            SumUseWallet = MoneySumToRound - MoneySum;
            return MoneySumToRound;
        }

        /// <summary>
        /// Заокруглення суми вниз до кратного pPrecision (різниця списується з гаманця, але не більше SumMaxWallet)
        /// </summary>
        public decimal RoundingDownPrice(decimal pPrice, decimal pPrecision)
        {
            MoneySumToRound = Math.Floor(pPrice / pPrecision) * pPrecision;
            // Якщо в гаманці не вистачає - списуємо скільки можна, до цілої гривні, але сума до сплати не може стати більшою за чек
            decimal MaxWallet = Math.Max(SumMaxWallet, 0);
            if (MoneySum - MoneySumToRound > MaxWallet)
                MoneySumToRound = Math.Min(Math.Ceiling(MoneySum - MaxWallet), MoneySum);
            SumUseWallet = MoneySumToRound - MoneySum;
            return MoneySumToRound;
        }

        private void MoneySumPayChange(object sender, TextChangedEventArgs e)
        {
            TextBox sum = sender as TextBox;
            ChangeSumPaymant = sum.Text;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("IsCashPayment"));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("ChangeSumPaymant"));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(RestMoney)));
        }

        /// <summary>
        /// Розрахунок суми до сплати з урахуванням заокруглення / списання з гаманця.
        /// pStep > 0 - заокруглити вгору до кратного pStep, pStep < 0 - списати з гаманця до кратного |pStep|, 0 - без заокруглення.
        /// </summary>
        private void Rounding(decimal pStep = 0)
        {
            if (pStep > 0)
                RoundingUpPrice(MoneySum, pStep);
            else if (pStep < 0)
                RoundingDownPrice(MoneySum, -pStep);
            else
            {
                MoneySumToRound = MoneySum; //навпроти всього
                SumUseWallet = 0;
            }
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(MoneySumToRound)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsCashPayment)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(RestMoney)));
        }

        /// <summary>
        /// Кнопки заокруглення: крок у Tag ("10" - вгору до 10грн, "-10" - списати до 10грн), без Tag - відміна заокруглень
        /// </summary>
        private void Round(object sender, RoutedEventArgs e)
        {
            Button btn = sender as Button;
            EnteringPriceManually = false;
            decimal.TryParse(btn?.Tag as string, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal Step);
            Rounding(Step);
            ChangeSumPaymant = MoneySumToRound.ToString();
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ChangeSumPaymant)));
        }

        /// <summary>
        /// Введення суми списання з гаманця вручну
        /// </summary>
        private void EnterWalletAmount(object sender, RoutedEventArgs e)
        {
            EnteringPriceManually = false;
            decimal MaxWallet = Math.Max(Math.Min(SumMaxWallet, MoneySum), 0);
            PaymentWindowUC_NumericPad.Desciption = $"Максимальна сума списання: {MaxWallet}";
            PaymentWindowUC_NumericPad.ValidationMask = "";
            PaymentWindowUC_NumericPad.Result = "";
            PaymentWindowUC_NumericPad.IsEnableComma = true;
            PaymentWindow_NumericPad.Visibility = Visibility.Visible;
            BackgroundPayment.Visibility = Visibility.Visible;
            PaymentWindowUC_NumericPad.CallBackResult = (string result) =>
            {
                BackgroundPayment.Visibility = Visibility.Collapsed;
                if (string.IsNullOrWhiteSpace(result))
                    return;
                if (!decimal.TryParse(result.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal Sum) || Sum < 0)
                {
                    MW.CustomMessage.Show($"Некоректна сума: {result}", "Помилка!", eTypeMessage.Error);
                    return;
                }
                if (Sum > MaxWallet)
                {
                    Sum = MaxWallet;
                    MW.CustomMessage.Show($"Вказана сума більша за максимально можливу ({MaxWallet}₴)", "Помилка!", eTypeMessage.Error);
                }

                MoneySumToRound = MoneySum - Sum; // сума до якої ми округлюємо стоїть навпроти всього
                SumUseWallet = -Sum;
                ChangeSumPaymant = MoneySumToRound.ToString();
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ChangeSumPaymant)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(MoneySumToRound)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsCashPayment)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(RestMoney)));
            };
        }

        private void _ButtonPaymentBonus(object sender, RoutedEventArgs e)
        {
            // MessageBox.Show("Оплата бонусами!");
            MW.TypeAccessWait = eTypeAccess.UseBonus;
            if (!MW.Blf.SetConfirm(MW?.AdminSSC, true))
                MW.SetStateView(eStateMainWindows.WaitAdmin, eTypeAccess.UseBonus, null);
        }

        private void OpenMoneyBoxButton(object sender, RoutedEventArgs e) => MW.StartOpenMoneyBox();

        private void _ButtonPaymentCashBack(object sender, RoutedEventArgs e)
        {
            Rounding();
            MW.IsCashBackPay = true;
            //MW?.EF.SetBankTerminal(bank);
            var task = Task.Run(() => MW.Blf.PrintAndCloseReceipt(null, eTypePay.Card, 0, SumCashDisbursement, 0, 0, true));
            MW.GiveRest = 0;
        }

        private void ButtonManagementCash(object sender, RoutedEventArgs e)
        {
            MW.Bl.ReplaceWorkplaceId(MW.curReceipt);
            _ButtonPaymentCash(null, null);
        }

        private void ButtonManagementCard(object sender, RoutedEventArgs e)
        {
            MW.Bl.ReplaceWorkplaceId(MW.curReceipt);
            Rounding();
            var r = MW.Bl.GetReceiptHead(MW.curReceipt, true);

            var task = Task.Run(() => MW.Blf.PrintAndCloseReceipt(r, eTypePay.Card, 0, SumCashDisbursement));
            MW.GiveRest = 0;
        }

        private void ButtonPostpaid(object sender, RoutedEventArgs e)
        {
            Rounding();
            MW.CustomMessage.Show("Закрити чек післяплати?", "Оплата товарів Glovo", eTypeMessage.Question);
            MW.CustomMessage.Result = (bool res) =>
            {
                if (res)
                {
                    var task = Task.Run(() => MW.Blf.PrintAndCloseReceipt(null, eTypePay.Postpaid, MoneySumToRound));
                }
            };
           
        }
    }
}
