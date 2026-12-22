using ModelMID.DB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Model;
namespace ModelMID
{
    public class Settings
    {
        public Settings() { }
        /// <summary>
        /// Код складу
        /// </summary>
        public int CodeWarehouse { get; set; }
        /// <summary>
        /// 55-Вопак,56-Spar
        /// </summary>
        public eShopTM CodeTM { get; set; }
        /// <summary>
        /// Мінімальна сума видачі готівки через касу
        /// </summary>
        public decimal SumDisbursementMin { get; set; }
        /// <summary>
        /// Максимальна сума видачі готівки через касу
        /// </summary>
        public decimal SumDisbursementMax { get; set; }
        /// <summary>
        /// Список пакетів
        /// </summary>
        public IEnumerable<decimal> Bags { get; set; }
        /// <summary>
        /// Код вагова одинація (кг)
        /// </summary>
        public int WeightCodeUnit { get; set; }
        /// <summary>
        /// максимальна вага власної сумки.
        /// </summary>
        public decimal MaxWeightBag { get; set; }
        /// <summary>
        /// Код товару скарбнички
        /// </summary>
        public long CodeWaresWallet { get; set; } = 163516;
        /// <summary>
        /// Код пакету який пропунує додати в чек
        /// </summary>
        public long CodePackagesBag { get; set; } = 193122;
        /// <summary>
        /// Текст в кінці чека
        /// </summary>
        public IEnumerable<string> Footer { get; set; }
        /// <summary>
        /// Склад Підприємець(Компанія)
        /// </summary>
        public int CodeWarehouseLink { get; set; }
        /// <summary>
        /// Робоче місце(каса) Підприємець(Компанія)
        /// </summary>
        public int IdWorkPlaceLink { get; set;}
        /// <summary>
        /// посилання на основний сервер.(куда скидати повідомлення)
        /// </summary>
        public int IdWorkPlaceMain { get; set; }
        /// <summary>
        /// Чи здійснювати контроль Акцизної марки на сервері.
        /// </summary>
        public bool IsCheckExciseStamp { get; set; }
        /// <summary>
        /// Чи відправляти чеки в 1С.
        /// </summary>
        public bool IsSend1C { get; set; } = true;
        /// <summary>
        /// Чи можна розраховуватись бонусамим.
        /// </summary>
        public bool IsPayBonus { get;set; } =true;
        /// <summary>
        /// Код в зовнішній системі
        /// </summary>
        public int CodeWarehouseExSystem { get; set; }
        /// <summary>
        /// Чи використовувати карточки SPAR Україна
        /// </summary>
        public bool IsUseCardSparUkraine { get; set; } = false;

        /// <summary>
        /// Api
        /// </summary>
        public string Api { get; set; }
        /// <summary>
        /// максимальна сума чека.
        /// </summary>
        public decimal MaxSumReceipt { get; set; }

        public IEnumerable<CustomerBarCode> CustomerBarCode { get; set; }

        public bool IsAlcoholLicense { get; set; }

        public bool IsTobaccoLicense { get; set; }
        public IEnumerable<FlagColor> FlagColor { get; set; }
        public  DeltaWeight[] DeltaWeight { get; set; }
        public long[] CodeWaresGiftCart { get; set; }
        public IEnumerable<string[]> CashBackCard { get; set; }        
        /// <summary>
        /// Чи є "Управлінські" чеки
        /// </summary>
        public bool IsManagement { get; set; }
        /// <summary>
        /// Чи є "Управлінські" чеки
        /// </summary>
        public bool IsManagementCard { get; set; }
        /// <summary>
        /// Чи доступна Розстрочка
        /// </summary>
        public bool  IsInstallment { get; set; }
        /// <summary>
        /// В який IdWorkPlace конвертуємо "Управлінські" чеки.
        /// </summary>
        public int IdWorkPlaceManagement { get; set; }

        public bool Is2CategoryMultyUse { get; set; }
        /// <summary>
        /// Чи треба відправляти на сервер Відкриття закриття зміни.
        /// </summary>
        public bool IsOpenCloseShift { get; set; }
        /// <summary>
        /// Чи можлива післяплата
        /// </summary>
        public bool IsPostpaid { get; set; }
        /// <summary>
        /// Чи відкриває зміну pRRO (Вчасно відкриє зміну автоматично при відповідному налаштуванні)
        /// </summary>
        public bool IsAutoOpenShiftRRO { get; set; }
        /// <summary>
        /// Відправляти на сервер опереції внесення винесення грошей тільки в Online
        /// </summary>
        public bool IsSendInOutMoneyOnline { get; set; }
        /// <summary>
        /// Білий список IP / підмереж (CIDR, напр. "10.1.5.0/24"), яким дозволено звертатись до TCP API (PortAPI).
        /// Localhost та IP робочих місць з WORKPLACE дозволені завжди. Порожньо або "*" - без обмежень.
        /// </summary>
        public string[] ApiAllowedIP { get; set; }

    }
}
