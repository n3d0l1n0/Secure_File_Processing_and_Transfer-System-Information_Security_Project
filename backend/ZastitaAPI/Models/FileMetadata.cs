namespace ZastitaAPI.Models
{
    public class FileMetadata
    {
        public string ImeFajla { get; set; } = string.Empty;
        public long VeličinaFajla { get; set; }
        public DateTime VremeKreiranja { get; set; }
        public string PrimenjeniAlgoritam { get; set; } = string.Empty;
        public string HešAlgoritam { get; set; } = string.Empty;
        public string Hash { get; set; } = string.Empty;
        public string IV { get; set; } = string.Empty; 
    }
}
