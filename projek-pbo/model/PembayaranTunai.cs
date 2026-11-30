namespace projek_pbo.model
{
    public class PembayaranTunai : Pembayaran
    {
        public const string NamaMetode = "Tunai";

        public decimal JumlahDiterima { get; }
        public decimal Kembalian => JumlahDiterima - Nominal;

        public override string Metode => NamaMetode;

        public PembayaranTunai(int id, decimal nominal, DateTime tanggal, StatusPembayaran status, decimal jumlahDiterima)
            : base(id, nominal, tanggal, status)
        {
            JumlahDiterima = jumlahDiterima;
        }

        public override void Proses()
        {
            PastikanBelumDiproses();
            if (JumlahDiterima < Nominal || JumlahDiterima > BatasNominal)
                throw new ArgumentException("Jumlah uang tunai tidak mencukupi atau di luar batas.");
            Lunasi();
        }
    }
}
