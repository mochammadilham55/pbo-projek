namespace projek_pbo.model
{
    public abstract class Pembayaran
    {
        protected const decimal BatasNominal = 9999999999.99m;

        public int Id { get; }
        public decimal Nominal { get; }
        public DateTime Tanggal { get; }
        public StatusPembayaran Status { get; private set; }

        public abstract string Metode { get; }

        protected Pembayaran(int id, decimal nominal, DateTime tanggal, StatusPembayaran status)
        {
            if (nominal <= 0 || nominal > BatasNominal)
                throw new ArgumentException("Total pembayaran di luar batas.");

            Id = id;
            Nominal = nominal;
            Tanggal = tanggal.Date;
            Status = status;
        }

        // Polymorphism: setiap metode pembayaran menentukan sendiri cara memprosesnya.
        public abstract void Proses();

        public void Lunasi()
        {
            if (Status == StatusPembayaran.Lunas)
                throw new InvalidOperationException("Pembayaran ini sudah lunas.");
            Status = StatusPembayaran.Lunas;
        }

        protected void PastikanBelumDiproses()
        {
            if (Status != StatusPembayaran.Belum)
                throw new InvalidOperationException("Pembayaran ini sudah diproses.");
        }

        protected void TungguVerifikasi()
        {
            PastikanBelumDiproses();
            Status = StatusPembayaran.MenungguVerifikasi;
        }

        public static Pembayaran Buat(string metode, decimal nominal, DateTime tanggal,
            decimal jumlahDiterima, string bankTujuan, string noReferensi)
        {
            return metode switch
            {
                PembayaranTunai.NamaMetode => new PembayaranTunai(0, nominal, tanggal,
                    StatusPembayaran.Belum, jumlahDiterima),
                PembayaranTransfer.NamaMetode => new PembayaranTransfer(0, nominal, tanggal,
                    StatusPembayaran.Belum, bankTujuan, noReferensi),
                _ => throw new ArgumentException("Metode pembayaran tidak valid.")
            };
        }
    }
}
