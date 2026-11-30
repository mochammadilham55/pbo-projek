namespace projek_pbo.model
{
    public class PembayaranTransfer : Pembayaran
    {
        public const string NamaMetode = "Transfer";
        private const int PanjangMaksimal = 50;

        public string BankTujuan { get; }
        public string NoReferensi { get; }

        public override string Metode => NamaMetode;

        public PembayaranTransfer(int id, decimal nominal, DateTime tanggal, StatusPembayaran status,
            string bankTujuan, string noReferensi) : base(id, nominal, tanggal, status)
        {
            BankTujuan = bankTujuan.Trim();
            NoReferensi = noReferensi.Trim();
        }

        // Uang transfer belum dianggap diterima sampai petugas memverifikasinya lewat Lunasi().
        public override void Proses()
        {
            if (BankTujuan.Length == 0 || NoReferensi.Length == 0 ||
                BankTujuan.Length > PanjangMaksimal || NoReferensi.Length > PanjangMaksimal)
                throw new ArgumentException($"Bank dan referensi transfer wajib diisi, maksimal {PanjangMaksimal} karakter.");
            TungguVerifikasi();
        }
    }
}
