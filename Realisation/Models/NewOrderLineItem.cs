namespace Realisation.Models
{
    public class NewOrderLineItem
    {
        public int IdProdukcii { get; set; }
        public string ProdukciyaNaimenovanie { get; set; }
        public decimal Kolichestvo { get; set; }
        public decimal Cena { get; set; }
        public decimal Summa
        {
            get { return Kolichestvo * Cena; }
        }
    }
}
