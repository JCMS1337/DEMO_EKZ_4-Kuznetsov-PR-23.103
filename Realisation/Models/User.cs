namespace Realisation.Models
{
    public class User
    {
        public int Id { get; set; }
        public string Login { get; set; }
        public string Parol { get; set; }
        public string FIO { get; set; }
        public string Rol { get; set; }
        public bool Zablokirovan { get; set; }
        public int NeudachnyePopytki { get; set; }
    }
}
