Imports System.IO
Imports System.Text.Json
Imports System.Text.Json.Serialization

' ============================================================
' STRUKTUR DATA PRODUK
' ============================================================
Public Class Produk
    Public Property Id As Integer
    Public Property Kode As String = ""
    Public Property Nama As String = ""
    Public Property Kategori As String = ""
    Public Property Harga As Decimal
    Public Property Stok As Integer
End Class

' ============================================================
' STRUKTUR ITEM DALAM TRANSAKSI
' ============================================================
Public Class ItemTrx
    Public Property ProdukId As Integer
    Public Property Nama As String
    Public Property Harga As Decimal
    Public Property Qty As Integer
    <JsonIgnore>
    Public ReadOnly Property Subtotal As Decimal
        Get
            Return Harga * Qty
        End Get
    End Property
End Class

' ============================================================
' STRUKTUR DATA TRANSAKSI
' ============================================================
Public Class Transaksi
    Public Property Nomor As String
    Public Property Waktu As Date
    Public Property Items As New List(Of ItemTrx)
    Public Property Subtotal As Decimal
    Public Property Diskon As Decimal
    Public Property Ppn As Decimal
    Public Property PpnPersen As Decimal
    Public Property Total As Decimal
    Public Property Bayar As Decimal
    Public Property Kembali As Decimal
End Class

' ============================================================
' STRUKTUR BARIS LAPORAN
' ============================================================
Public Class BarisLap
    Public Property Nomor As String
    Public Property Jam As String
    Public Property Item As String
    Public Property Total As Decimal
End Class

' ============================================================
' PENGATURAN IDENTITAS DAN INFORMASI RESTORAN
' ============================================================
Public Class RestoSetting
    Public Property Nama As String = "Resto Saya"
    Public Property Alamat As String = ""
    Public Property Logo As String = ""
    Public Property PpnPersen As Decimal = 11
    Public Property Catatan As String = "Terima kasih telah berbelanja"
End Class

' ============================================================
' PENAMPUNG DATA PRODUK, TRANSAKSI, DAN PENGATURAN
' ============================================================
Public Class Data
    Public Property DaftarProduk As New List(Of Produk)
    Public Property DaftarTransaksi As New List(Of Transaksi)
    Public Property Pengaturan As New RestoSetting
End Class

' ============================================================
' PENYIMPANAN DAN PEMUATAN DATA APLIKASI
' ============================================================
' Penyimpanan data ke file JSON di folder AppData pengguna
Public Module Store
    Private ReadOnly Folder As String = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KasirResto")
    Private ReadOnly Jalur As String = Path.Combine(Folder, "data.json")

    Public Function JalurLogo(nama As String) As String
        Return Path.Combine(Folder, nama)
    End Function

    Public Function Muat() As Data
        Try
            If File.Exists(Jalur) Then
                Dim d = JsonSerializer.Deserialize(Of Data)(File.ReadAllText(Jalur))
                If d IsNot Nothing Then
                    Dim contohLama = {
                        ("8991001", "Indomie Goreng", "Makanan"),
                        ("8991002", "Roti Tawar", "Makanan"),
                        ("8991003", "Biskuit Kelapa", "Makanan"),
                        ("8992001", "Air Mineral 600ml", "Minuman"),
                        ("8992002", "Teh Botol", "Minuman"),
                        ("8992003", "Kopi Sachet", "Minuman"),
                        ("8993001", "Beras 5kg", "Sembako"),
                        ("8993002", "Minyak Goreng 1L", "Sembako"),
                        ("8993003", "Gula Pasir 1kg", "Sembako"),
                        ("8994001", "Sabun Mandi", "Lainnya")
                    }

                    Dim masihDataContohLama =
                        d.DaftarTransaksi.Count = 0 AndAlso
                        d.DaftarProduk.Count = contohLama.Length AndAlso
                        contohLama.All(Function(x) d.DaftarProduk.Any(
                            Function(p) p.Kode = x.Item1 AndAlso
                                        p.Nama = x.Item2 AndAlso
                                        p.Kategori = x.Item3))

                    If masihDataContohLama Then
                        d.DaftarProduk = ProdukContoh()
                        Simpan(d)
                    End If

                    Return d
                End If
            End If
        Catch
        End Try

        Dim baru As New Data
        baru.DaftarProduk = ProdukContoh()
        Return baru
    End Function

    ' ========================================================
    ' Produk Contoh
    ' ========================================================
    Private Function ProdukContoh() As List(Of Produk)
        Dim contoh = {
            ("8991001", "Nasi Goreng Spesial", "Makanan", 25000D, 30),
            ("8991002", "Mie Goreng Jawa", "Makanan", 22000D, 30),
            ("8991003", "Ayam Geprek", "Makanan", 23000D, 25),
            ("8991004", "Nasi Ayam Bakar", "Makanan", 28000D, 25),
            ("8991005", "Soto Ayam", "Makanan", 20000D, 20),
            ("8991006", "Bakso Sapi", "Makanan", 21000D, 20),
            ("8992001", "Es Teh Manis", "Minuman", 6000D, 50),
            ("8992002", "Es Jeruk", "Minuman", 8000D, 40),
            ("8992003", "Air Mineral", "Minuman", 5000D, 60),
            ("8992004", "Kopi Susu", "Minuman", 15000D, 30),
            ("8992005", "Jus Alpukat", "Minuman", 16000D, 25),
            ("8992006", "Cappuccino", "Minuman", 18000D, 25)
        }

        Dim daftar As New List(Of Produk)
        Dim n = 0
        For Each x In contoh
            n += 1
            daftar.Add(New Produk With {
                .Id = n,
                .Kode = x.Item1,
                .Nama = x.Item2,
                .Kategori = x.Item3,
                .Harga = x.Item4,
                .Stok = x.Item5
            })
        Next

        Return daftar
    End Function

    ' ========================================================
    ' MENYIMPAN PERUBAHAN DATA KE FILE JSON
    ' ========================================================
    Public Sub Simpan(d As Data)
        Directory.CreateDirectory(Folder)
        File.WriteAllText(Jalur, JsonSerializer.Serialize(d, New JsonSerializerOptions With {.WriteIndented = True}))
    End Sub
End Module
