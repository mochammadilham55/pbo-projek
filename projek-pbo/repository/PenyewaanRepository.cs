using Npgsql;
using projek_pbo.model;

namespace projek_pbo.repository
{
    public class PenyewaanRepository : IPenyewaanRepository
    {
        // Kolom alat dibaca apa adanya (a.*) agar bisa dipetakan oleh AlatRepository.Petakan.
        // Kolom penyewaan dan penyewa diberi alias supaya tidak bentrok dengan kolom alat.
        private const string SqlPilih =
            "SELECT a.*, " +
            "       s.id AS sewa_id, s.tarif_per_hari AS sewa_tarif, s.tanggal_mulai, " +
            "       s.tanggal_rencana_kembali, s.status AS sewa_status, " +
            "       p.id AS penyewa_id, p.nama AS penyewa_nama, p.no_telepon, p.alamat, b.* " +
            "FROM penyewaan s " +
            "JOIN penyewa p ON p.id = s.penyewa_id " +
            "JOIN alat a ON a.kode = s.alat_kode " +
            "LEFT JOIN LATERAL (" + SqlPembayaran + "WHERE penyewaan_id = s.id ORDER BY id DESC LIMIT 1) b ON TRUE ";

        private static Penyewaan Petakan(NpgsqlDataReader r)
        {
            var penyewa = new Penyewa(
                (int)r["penyewa_id"],
                (string)r["penyewa_nama"],
                r["no_telepon"] as string ?? "",
                r["alamat"] as string ?? "");

            return new Penyewaan(
                (int)r["sewa_id"],
                penyewa,
                AlatRepository.Petakan(r),
                (decimal)r["sewa_tarif"],
                r.GetFieldValue<DateTime>(r.GetOrdinal("tanggal_mulai")),
                r.GetFieldValue<DateTime>(r.GetOrdinal("tanggal_rencana_kembali")),
                Enum.Parse<StatusSewa>((string)r["sewa_status"]),
                r["bayar_id"] is DBNull ? null : PetakanPembayaran(r));
        }

        private const string SqlPembayaran =
            "SELECT id AS bayar_id, metode AS bayar_metode, nominal AS bayar_nominal, tanggal AS bayar_tanggal, " +
            "status AS bayar_status, jumlah_diterima, bank_tujuan, no_referensi FROM pembayaran ";

        // Satu tabel untuk seluruh hierarki: kolom metode menentukan subclass yang dibuat.
        private static Pembayaran PetakanPembayaran(NpgsqlDataReader r)
        {
            int id = (int)r["bayar_id"];
            decimal nominal = (decimal)r["bayar_nominal"];
            DateTime tanggal = r.GetFieldValue<DateTime>(r.GetOrdinal("bayar_tanggal"));
            var status = Enum.Parse<StatusPembayaran>((string)r["bayar_status"]);

            return (string)r["bayar_metode"] switch
            {
                PembayaranTunai.NamaMetode => new PembayaranTunai(id, nominal, tanggal, status,
                    r["jumlah_diterima"] as decimal? ?? nominal),
                PembayaranTransfer.NamaMetode => new PembayaranTransfer(id, nominal, tanggal, status,
                    r["bank_tujuan"] as string ?? "", r["no_referensi"] as string ?? ""),
                var metode => throw new InvalidOperationException($"Metode pembayaran {metode} tidak dikenal.")
            };
        }

        public Penyewaan? AmbilSewa(int id)
        {
            return databaseHelper.AmbilDaftar(SqlPilih + "WHERE s.id = @id", Petakan, ("@id", id)).FirstOrDefault();
        }

        public void UbahStatusPembayaran(Pembayaran pembayaran)
        {
            int jumlah = databaseHelper.Eksekusi(
                "UPDATE pembayaran SET status = @status WHERE id = @id AND status <> 'Lunas'",
                ("@status", pembayaran.Status.ToString()), ("@id", pembayaran.Id));
            if (jumlah != 1)
                throw new InvalidOperationException("Status pembayaran telah berubah. Muat ulang data.");
        }

        public List<Penyewa> AmbilPenyewa()
        {
            return databaseHelper.AmbilDaftar("SELECT * FROM penyewa ORDER BY nama, id",
                r => new Penyewa((int)r["id"], (string)r["nama"], r["no_telepon"] as string ?? "", r["alamat"] as string ?? ""));
        }

        public List<AlatPertanian> AmbilAlatTersedia()
        {
            return databaseHelper.AmbilDaftar("SELECT * FROM alat WHERE status = 'Tersedia' AND kondisi <> 'PerluServis' ORDER BY kode", AlatRepository.Petakan);
        }

        public List<Penyewaan> AmbilRiwayat(string cari)
        {
            return databaseHelper.AmbilDaftar(
                SqlPilih +
                "WHERE p.nama ILIKE @cari OR a.kode ILIKE @cari OR a.nama ILIKE @cari " +
                "ORDER BY s.tanggal_mulai DESC, s.id DESC",
                Petakan,
                ("@cari", "%" + cari.Trim() + "%"));
        }

        public int SimpanSewaDanPembayaran(Penyewaan sewa)
        {
            Pembayaran bayar = sewa.Pembayaran
                ?? throw new InvalidOperationException("Penyewaan belum memiliki pembayaran.");
            int id = 0;
            databaseHelper.JalankanTransaksi((conn, tx) =>
            {
                // UPDATE bersyarat mengunci alat dan mencegah dua petugas menyewa alat yang sama.
                using var kunci = databaseHelper.BuatCommand(conn, tx,
                    "UPDATE alat SET status = @status WHERE kode = @kode AND status = 'Tersedia' AND kondisi <> 'PerluServis' AND tarif_per_hari = @tarif " +
                    "AND NOT EXISTS (SELECT 1 FROM penyewaan WHERE alat_kode = @kode AND status = 'Aktif')",
                    ("@status", sewa.Alat.Status.ToString()), ("@kode", sewa.Alat.Kode), ("@tarif", sewa.TarifPerHari));
                if (kunci.ExecuteNonQuery() != 1)
                    throw new InvalidOperationException("Alat atau tarif telah berubah. Muat ulang data.");

                int idPenyewa = sewa.Penyewa.Id;
                if (idPenyewa == 0)
                {
                    using var pelanggan = databaseHelper.BuatCommand(conn, tx,
                        "INSERT INTO penyewa (nama, no_telepon, alamat) VALUES (@nama, @telepon, @alamat) RETURNING id",
                        ("@nama", sewa.Penyewa.Nama), ("@telepon", sewa.Penyewa.NoTelepon), ("@alamat", sewa.Penyewa.Alamat));
                    idPenyewa = (int)pelanggan.ExecuteScalar()!;
                }

                using var transaksi = databaseHelper.BuatCommand(conn, tx,
                    "INSERT INTO penyewaan (penyewa_id, alat_kode, tarif_per_hari, tanggal_mulai, tanggal_rencana_kembali, status) " +
                    "VALUES (@penyewa, @kode, @tarif, @mulai, @kembali, @status) RETURNING id",
                    ("@status", sewa.Status.ToString()), ("@penyewa", idPenyewa), ("@kode", sewa.Alat.Kode), ("@tarif", sewa.TarifPerHari),
                    ("@mulai", DateOnly.FromDateTime(sewa.TanggalMulai)), ("@kembali", DateOnly.FromDateTime(sewa.TanggalRencanaKembali)));
                id = (int)transaksi.ExecuteScalar()!;

                using var pembayaran = databaseHelper.BuatCommand(conn, tx,
                    "INSERT INTO pembayaran (penyewaan_id, metode, nominal, tanggal, status, jumlah_diterima, bank_tujuan, no_referensi) " +
                    "VALUES (@id, @metode, @nominal, @tanggal, @status, @diterima, @bank, @ref)",
                    ("@id", id), ("@metode", bayar.Metode), ("@nominal", bayar.Nominal),
                    ("@tanggal", DateOnly.FromDateTime(bayar.Tanggal)), ("@status", bayar.Status.ToString()),
                    ("@diterima", (bayar as PembayaranTunai)?.JumlahDiterima),
                    ("@bank", (bayar as PembayaranTransfer)?.BankTujuan), ("@ref", (bayar as PembayaranTransfer)?.NoReferensi));
                pembayaran.ExecuteNonQuery();
            });
            return id;
        }

        public List<Penyewaan> AmbilSewaAktif(string namaPenyewa)
        {
            return databaseHelper.AmbilDaftar(
                SqlPilih +
                "WHERE s.status = 'Aktif' AND p.nama ILIKE @nama " +
                "ORDER BY s.tanggal_rencana_kembali",
                Petakan,
                ("@nama", "%" + namaPenyewa.Trim() + "%"));
        }

        public List<Penyewaan> AmbilTerakhir(int jumlah)
        {
            return databaseHelper.AmbilDaftar(
                SqlPilih + "ORDER BY s.tanggal_mulai DESC, s.id DESC LIMIT @jumlah",
                Petakan,
                ("@jumlah", jumlah));
        }

        public int HitungAktif()
        {
            return Convert.ToInt32(databaseHelper.AmbilNilai(
                "SELECT COUNT(*) FROM penyewaan WHERE status = @status",
                ("@status", StatusSewa.Aktif.ToString())));
        }

        public int HitungTerlambat(DateTime hariIni)
        {
            return Convert.ToInt32(databaseHelper.AmbilNilai(
                "SELECT COUNT(*) FROM penyewaan WHERE status = @status AND tanggal_rencana_kembali < @hariIni",
                ("@status", StatusSewa.Aktif.ToString()),
                ("@hariIni", DateOnly.FromDateTime(hariIni))));
        }

        // Rentang tanggal [awal, akhir): awal ikut dihitung, akhir tidak.
        public decimal TotalPembayaranLunas(DateTime awal, DateTime akhir)
        {
            return Convert.ToDecimal(databaseHelper.AmbilNilai(
                "SELECT COALESCE(SUM(nominal), 0) FROM pembayaran " +
                "WHERE status = @status AND tanggal >= @awal AND tanggal < @akhir",
                ("@status", "Lunas"),
                ("@awal", DateOnly.FromDateTime(awal)),
                ("@akhir", DateOnly.FromDateTime(akhir))));
        }
    }
}
