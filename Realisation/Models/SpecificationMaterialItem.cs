namespace Realisation.Models
{
    public class SpecificationMaterialItem
    {
        public string MaterialKod { get; set; }
        public string MaterialNaimenovanie { get; set; }
        public string EdinicaIzmereniya { get; set; }
        public decimal NormaRashoda { get; set; }
        public decimal VyhodProdukcii { get; set; }
        public decimal CenaMateriala { get; set; }
        public decimal StoimostNaEdinicu { get; set; }
    }
}
