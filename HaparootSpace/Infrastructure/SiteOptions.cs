namespace HaparootSpace.Infrastructure
{
    // "Site" section of appsettings: contact info shown in the footer and on the location page.
    public class SiteOptions
    {
        public string MenuUrl { get; set; } = "/menu/";
        public string Address { get; set; } = "خیابان سمیه، بین مفتح و ایرانشهر، پلاک ۱۴۷";
        public string Phone { get; set; } = "";
        public string Hours { get; set; } = "هر روز ۸ صبح تا ۱۱ شب";
        public string Instagram { get; set; } = "https://instagram.com/cafe.haparoot/";
        public string Telegram { get; set; } = "";
        public double Latitude { get; set; } = 35.70562;
        public double Longitude { get; set; } = 51.4232;
        public int MapZoom { get; set; } = 16;
        public string NeshanKey { get; set; } = "";
    }
}
