using System;

namespace Realisation.Models
{
    public class OrderCostItem
    {
        public int IdZakaza { get; set; }
        public string NomerZakaza { get; set; }
        public DateTime DataZakaza { get; set; }
        public string Zakazchik { get; set; }
        public string Ispolnitel { get; set; }
        public string OformilPolzovatel { get; set; }
        public string Produkciya { get; set; }
        public int KolichestvoPoziciy { get; set; }
        public decimal ObshcheeKolichestvo { get; set; }
        public decimal StoimostMaterialov { get; set; }
        public decimal PolnayaStoimost { get; set; }
    }
}
