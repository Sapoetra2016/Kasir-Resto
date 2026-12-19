Imports System.ComponentModel
Imports System.Drawing
Imports System.Drawing.Printing
Imports System.Globalization
Imports System.IO
Imports System.Text
Imports System.Windows.Forms

' ============================================================
' HALAMAN AWAL / TITIK MASUK APLIKASI
' ============================================================
Module Program
    <STAThread>
    Sub Main()
        Application.EnableVisualStyles()
        Application.SetCompatibleTextRenderingDefault(False)
        Application.Run(New MainForm())
    End Sub
End Module

' ============================================================
' FORM UTAMA DAN DEKLARASI KOMPONEN APLIKASI
' ============================================================
Public Class MainForm
    Inherits Form

    Private ReadOnly Budaya As New CultureInfo("id-ID")

    Private db As Data = Store.Muat()
    Private ReadOnly keranjang As New BindingList(Of ItemTrx)
    Private sedangMuat As Boolean

    Private ReadOnly txtCari As New TextBox With {.Width = 280, .PlaceholderText = "Cari nama / scan kode, lalu Enter"}
    Private ReadOnly cmbKat As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList, .Width = 150}
    Private ReadOnly gProduk, gCart, gMaster, gLap As New DataGridView
    Private ReadOnly nDiskon As New NumericUpDown With {.Maximum = 1000000000, .ThousandsSeparator = True, .Increment = 1000}
    Private ReadOnly nBayar As New NumericUpDown With {.Maximum = 1000000000, .ThousandsSeparator = True, .Increment = 1000}
    Private ReadOnly lblSub, lblPpn, lblTotal, lblKembali As New Label
    Private ReadOnly btnBayar As New Button With {.Text = "Bayar", .Height = 44, .Dock = DockStyle.Fill, .Enabled = False,
                                                  .FlatStyle = FlatStyle.Flat, .BackColor = Color.Teal, .ForeColor = Color.White}
    Private ReadOnly dtp As New DateTimePicker With {.Format = DateTimePickerFormat.Short, .Width = 120}
    Private ReadOnly lblOmzet, lblJml As New Label

    ' Identitas Resto & logo
    Private logo As Image
    Private ReadOnly picLogo As New PictureBox With {.SizeMode = PictureBoxSizeMode.Zoom, .BackColor = Color.White}
    Private ReadOnly lblBrand As New Label With {.ForeColor = Color.White, .Font = New Font("Segoe UI", 15, FontStyle.Bold), .AutoSize = True}
    Private ReadOnly txtSNama, txtSAlamat As New TextBox
    Private ReadOnly nPpn As New NumericUpDown With {.Maximum = 100, .DecimalPlaces = 1}
    Private ReadOnly txtCatatan As New TextBox With {.Multiline = True, .ScrollBars = ScrollBars.Vertical}
    Private ReadOnly picPrev As New PictureBox With {.SizeMode = PictureBoxSizeMode.Zoom, .BackColor = Color.White, .BorderStyle = BorderStyle.FixedSingle}
    Private ReadOnly btnHapusLogo As New Button With {.Text = "Hapus logo", .AutoSize = True, .MinimumSize = New Size(110, 34)}

    ' ========================================================
    ' FUNGSI BANTUAN FORMAT ANGKA DAN TAMPILAN
    ' ========================================================
    Private Function N(x As Decimal) As String
        Return x.ToString("N0", Budaya)
    End Function

    Private Function Rp(x As Decimal) As String
        Return "Rp" & N(x)
    End Function

    Private Function Tombol(teks As String, aksi As Action) As Button
        Dim b As New Button With {.Text = teks, .AutoSize = True, .MinimumSize = New Size(80, 32)}
        AddHandler b.Click, Sub() aksi()
        Return b
    End Function

    Private Sub Baris(t As TableLayoutPanel, teks As String, c As Control)
        t.Controls.Add(New Label With {.Text = teks, .AutoSize = True, .Anchor = AnchorStyles.Left, .Margin = New Padding(3, 8, 3, 8)})
        c.Dock = DockStyle.Fill
        t.Controls.Add(c)
    End Sub

    Private Sub GayaGrid(g As DataGridView)
        g.Dock = DockStyle.Fill
        g.ReadOnly = True
        g.AllowUserToAddRows = False
        g.AllowUserToDeleteRows = False
        g.RowHeadersVisible = False
        g.MultiSelect = False
        g.SelectionMode = DataGridViewSelectionMode.FullRowSelect
        g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        g.BackgroundColor = Color.White
    End Sub

    Private Sub FormatGrid(g As DataGridView)
        For Each c As DataGridViewColumn In g.Columns
            If c.Name = "Id" OrElse c.Name = "ProdukId" Then c.Visible = False
            If c.ValueType Is GetType(Decimal) Then
                c.DefaultCellStyle.Format = "N0"
                c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
            End If
        Next
    End Sub

    ' ========================================================
    ' INISIALISASI FORM DAN EVENT KOMPONEN
    ' ========================================================
    Public Sub New()
        Text = "Kasir Resto"
        Width = 1180
        Height = 740
        StartPosition = FormStartPosition.CenterScreen
        Font = New Font("Segoe UI", 10)

        For Each g In {gProduk, gCart, gMaster, gLap}
            GayaGrid(g)
        Next
        For Each l In {lblSub, lblPpn, lblTotal, lblKembali}
            l.AutoSize = False
            l.Height = 30
            l.TextAlign = ContentAlignment.MiddleRight
        Next
        lblTotal.Font = New Font("Segoe UI", 18, FontStyle.Bold)
        lblTotal.Height = 44
        lblKembali.Font = New Font("Segoe UI", 12, FontStyle.Bold)
        lblOmzet.AutoSize = True : lblJml.AutoSize = True
        lblOmzet.Margin = New Padding(16, 8, 3, 3) : lblJml.Margin = New Padding(16, 8, 3, 3)

        Dim tabs As New TabControl With {.Dock = DockStyle.Fill}
        tabs.TabPages.AddRange({TabKasir(), TabProduk(), TabLaporan(), TabPengaturan()})

        ' Header: logo + nama Resto
        Dim hdr As New Panel With {.Dock = DockStyle.Top, .Height = 60, .BackColor = Color.FromArgb(27, 42, 47)}
        picLogo.SetBounds(12, 8, 44, 44)
        lblBrand.Top = 14
        hdr.Controls.AddRange({picLogo, lblBrand})
        Controls.Add(tabs)
        Controls.Add(hdr)

        AddHandler txtCari.TextChanged, Sub() RefreshProduk()
        AddHandler cmbKat.SelectedIndexChanged, Sub()
                                                    If Not sedangMuat Then RefreshProduk()
                                                End Sub
        AddHandler txtCari.KeyDown, AddressOf CariEnter
        AddHandler gProduk.CellDoubleClick, Sub(s, e)
                                                Dim p = TryCast(gProduk.CurrentRow?.DataBoundItem, Produk)
                                                If p IsNot Nothing Then Tambah(p)
                                            End Sub
        AddHandler nDiskon.ValueChanged, Sub() UpdateTotal()
        AddHandler nBayar.ValueChanged, Sub() UpdateTotal()
        AddHandler btnBayar.Click, Sub() ProsesBayar()
        AddHandler dtp.ValueChanged, Sub() RefreshLaporan()
        AddHandler tabs.SelectedIndexChanged, Sub() RefreshLaporan()
    End Sub

    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        gCart.DataSource = keranjang
        FormatGrid(gCart)
        RefreshSemua()
        txtSNama.Text = db.Pengaturan.Nama
        txtSAlamat.Text = db.Pengaturan.Alamat
        nPpn.Value = Math.Min(100D, Math.Max(0D, db.Pengaturan.PpnPersen))
        txtCatatan.Text = db.Pengaturan.Catatan
        RefreshBrand()
    End Sub

    ' ========================================================
    ' HALAMAN KASIR DAN KERANJANG BELANJA
    ' ========================================================
    Private Function TabKasir() As TabPage
        Dim tp As New TabPage("Kasir")
        Dim tl As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 2}
        tl.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 58))
        tl.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 42))

        Dim kiri As New Panel With {.Dock = DockStyle.Fill}
        Dim atas As New FlowLayoutPanel With {.Dock = DockStyle.Top, .Height = 42}
        atas.Controls.AddRange({txtCari, cmbKat})
        kiri.Controls.Add(gProduk)
        kiri.Controls.Add(atas)

        Dim kanan As New Panel With {.Dock = DockStyle.Fill}
        Dim tombolCart As New FlowLayoutPanel With {.Dock = DockStyle.Top, .Height = 42}
        tombolCart.Controls.AddRange({Tombol("+", Sub() UbahQty(1)), Tombol("−", Sub() UbahQty(-1)), Tombol("Hapus", Sub() UbahQty(-9999))})
        Dim t As New TableLayoutPanel With {.Dock = DockStyle.Bottom, .AutoSize = True, .ColumnCount = 2}
        t.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 40))
        t.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 60))
        Baris(t, "Subtotal", lblSub)
        Baris(t, "Diskon (Rp)", nDiskon)
        Baris(t, "PPN", lblPpn)
        Baris(t, "Total", lblTotal)
        Baris(t, "Uang diterima", nBayar)
        Baris(t, "", Tombol("Uang pas", Sub() nBayar.Value = Math.Min(nBayar.Maximum, Hitung().Total)))
        Baris(t, "Kembalian", lblKembali)
        Dim bk = Tombol("Kosongkan", Sub() Kosongkan())
        bk.Dock = DockStyle.Fill : bk.Height = 44
        t.Controls.Add(bk)
        t.Controls.Add(btnBayar)
        kanan.Controls.Add(gCart)
        kanan.Controls.Add(tombolCart)
        kanan.Controls.Add(t)

        tl.Controls.Add(kiri, 0, 0)
        tl.Controls.Add(kanan, 1, 0)
        tp.Controls.Add(tl)
        Return tp
    End Function

    ' ========================================================
    ' HALAMAN MANAJEMEN PRODUK
    ' ========================================================
    Private Function TabProduk() As TabPage
        Dim tp As New TabPage("Produk")
        Dim bar As New FlowLayoutPanel With {.Dock = DockStyle.Top, .Height = 44}
        bar.Controls.AddRange({Tombol("Tambah", Sub() TambahProduk()), Tombol("Ubah", Sub() UbahProduk()), Tombol("Hapus", Sub() HapusProduk())})
        tp.Controls.Add(gMaster)
        tp.Controls.Add(bar)
        Return tp
    End Function

    ' ========================================================
    ' HALAMAN LAPORAN TRANSAKSI
    ' ========================================================
    Private Function TabLaporan() As TabPage
        Dim tp As New TabPage("Laporan")
        Dim bar As New FlowLayoutPanel With {.Dock = DockStyle.Top, .Height = 44}
        bar.Controls.AddRange({New Label With {.Text = "Tanggal", .AutoSize = True, .Margin = New Padding(3, 8, 3, 3)}, dtp,
                               lblOmzet, lblJml, Tombol("Lihat struk", Sub() LihatStruk()), Tombol("Ekspor CSV", Sub() EksporCsv())})
        tp.Controls.Add(gLap)
        tp.Controls.Add(bar)
        Return tp
    End Function

    ' ========================================================
    ' HALAMAN PENGATURAN RESTORAN
    ' ========================================================
    Private Function TabPengaturan() As TabPage
        Dim tp As New TabPage("Pengaturan")
        Dim p As New Panel With {.Dock = DockStyle.Fill, .AutoScroll = True}
        Dim lb = Function(teks As String, y As Integer) New Label With {.Text = teks, .Left = 20, .Top = y + 4, .AutoSize = True}
        txtSNama.SetBounds(180, 20, 340, 28)
        txtSAlamat.SetBounds(180, 64, 340, 28)
        nPpn.SetBounds(180, 108, 90, 28)
        txtCatatan.SetBounds(180, 152, 340, 80)
        Dim bSimpan = Tombol("Simpan pengaturan", Sub() SimpanPengaturan())
        bSimpan.Location = New Point(180, 244)
        picPrev.SetBounds(180, 308, 200, 120)
        Dim bPilih = Tombol("Pilih logo...", Sub() PilihLogo())
        bPilih.Location = New Point(180, 440)
        btnHapusLogo.Location = New Point(300, 440)
        AddHandler btnHapusLogo.Click, Sub() HapusLogo()
        Dim ketPpn As New Label With {.Text = "isi 0 jika tanpa PPN", .Left = 280, .Top = 112, .AutoSize = True, .ForeColor = Color.Gray}
        Dim ketLogo As New Label With {.Text = "PNG, JPG, BMP, atau GIF. Gambar diperkecil otomatis. Logo tampil di header dan struk.",
                                       .Left = 180, .Top = 484, .AutoSize = True, .ForeColor = Color.Gray}
        p.Controls.AddRange({lb("Nama Resto", 20), lb("Alamat / telepon", 64), lb("PPN (%)", 108), lb("Teks bawah struk", 152), lb("Logo Resto", 308),
                             txtSNama, txtSAlamat, nPpn, ketPpn, txtCatatan, bSimpan, picPrev, bPilih, btnHapusLogo, ketLogo})
        tp.Controls.Add(p)
        Return tp
    End Function

    ' ========================================================
    ' PENGATURAN IDENTITAS RESTORAN DAN LOGO
    ' ========================================================
    Private Sub MuatLogo()
        picLogo.Image = Nothing
        picPrev.Image = Nothing
        If logo IsNot Nothing Then
            logo.Dispose()
            logo = Nothing
        End If
        If db.Pengaturan.Logo = "" Then Return
        Dim f = Store.JalurLogo(db.Pengaturan.Logo)
        If File.Exists(f) Then
            Using tmp = Image.FromFile(f)
                logo = New Bitmap(tmp)
            End Using
        End If
    End Sub

    Private Sub RefreshBrand()
        MuatLogo()
        Dim nama = If(db.Pengaturan.Nama = "", "Resto Saya", db.Pengaturan.Nama)
        lblBrand.Text = nama
        Text = nama & " - Kasir"
        picLogo.Image = logo
        picLogo.Visible = logo IsNot Nothing
        picPrev.Image = logo
        btnHapusLogo.Enabled = logo IsNot Nothing
        lblBrand.Left = If(picLogo.Visible, 66, 16)
    End Sub

    Private Sub SimpanPengaturan()
        db.Pengaturan.Nama = If(txtSNama.Text.Trim() = "", "Resto Saya", txtSNama.Text.Trim())
        db.Pengaturan.Alamat = txtSAlamat.Text.Trim()
        db.Pengaturan.PpnPersen = nPpn.Value
        db.Pengaturan.Catatan = txtCatatan.Text.Trim()
        Store.Simpan(db)
        RefreshBrand()
        UpdateTotal()
        MessageBox.Show("Pengaturan disimpan.", "Pengaturan", MessageBoxButtons.OK, MessageBoxIcon.Information)
    End Sub

    Private Sub PilihLogo()
        Using dlg As New OpenFileDialog With {.Filter = "Gambar|*.png;*.jpg;*.jpeg;*.bmp;*.gif", .Title = "Pilih logo Resto"}
            If dlg.ShowDialog(Me) <> DialogResult.OK Then Return
            Try
                Dim tujuan = Store.JalurLogo("logo.png")
                Directory.CreateDirectory(Path.GetDirectoryName(tujuan))
                Using src = Image.FromFile(dlg.FileName)
                    Dim skala = Math.Min(1.0, 256.0 / Math.Max(src.Width, src.Height))
                    Dim w = Math.Max(1, CInt(src.Width * skala))
                    Dim h = Math.Max(1, CInt(src.Height * skala))
                    Using bmp As New Bitmap(w, h)
                        Using g = Graphics.FromImage(bmp)
                            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic
                            g.DrawImage(src, 0, 0, w, h)
                        End Using
                        bmp.Save(tujuan, System.Drawing.Imaging.ImageFormat.Png)
                    End Using
                End Using
                db.Pengaturan.Logo = "logo.png"
                Store.Simpan(db)
                RefreshBrand()
            Catch ex As Exception
                MessageBox.Show("Gambar tidak bisa dibaca: " & ex.Message, "Logo", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End Try
        End Using
    End Sub

    Private Sub HapusLogo()
        Try
            Dim f = Store.JalurLogo(db.Pengaturan.Logo)
            If db.Pengaturan.Logo <> "" AndAlso File.Exists(f) Then File.Delete(f)
        Catch
        End Try
        db.Pengaturan.Logo = ""
        Store.Simpan(db)
        RefreshBrand()
    End Sub

    ' ========================================================
    ' PEMBARUAN DATA PRODUK DAN LAPORAN
    ' ========================================================
    ' ---------- Refresh tampilan ----------
    Private Sub RefreshSemua()
        RefreshKategori()
        RefreshProduk()
        gMaster.DataSource = db.DaftarProduk.ToList()
        FormatGrid(gMaster)
        RefreshLaporan()
        UpdateTotal()
    End Sub

    Private Sub RefreshKategori()
        sedangMuat = True
        Dim pilih = If(cmbKat.SelectedItem, "Semua").ToString()
        cmbKat.Items.Clear()
        cmbKat.Items.Add("Semua")
        cmbKat.Items.AddRange(KategoriAda())
        cmbKat.SelectedItem = If(cmbKat.Items.Contains(pilih), pilih, "Semua")
        sedangMuat = False
    End Sub

    Private Function KategoriAda() As Object()
        Return db.DaftarProduk.Select(Function(p) p.Kategori).Distinct().OrderBy(Function(k) k).Cast(Of Object).ToArray()
    End Function

    Private Sub RefreshProduk()
        Dim q = txtCari.Text.Trim().ToLower()
        Dim kat = If(cmbKat.SelectedItem, "Semua").ToString()
        gProduk.DataSource = db.DaftarProduk.Where(Function(p) (kat = "Semua" OrElse p.Kategori = kat) AndAlso
            (q = "" OrElse p.Nama.ToLower().Contains(q) OrElse p.Kode = txtCari.Text.Trim())).ToList()
        FormatGrid(gProduk)
    End Sub

    Private Sub RefreshLaporan()
        Dim l = db.DaftarTransaksi.Where(Function(t) t.Waktu.Date = dtp.Value.Date).OrderByDescending(Function(t) t.Waktu).ToList()
        lblOmzet.Text = "Omzet: " & Rp(l.Sum(Function(t) t.Total))
        lblJml.Text = $"Transaksi: {l.Count}   Barang terjual: {l.Sum(Function(t) t.Items.Sum(Function(i) i.Qty))}"
        gLap.DataSource = l.Select(Function(t) New BarisLap With {
            .Nomor = t.Nomor, .Jam = t.Waktu.ToString("HH:mm"),
            .Item = String.Join(", ", t.Items.Select(Function(i) i.Qty & "x " & i.Nama)), .Total = t.Total}).ToList()
        FormatGrid(gLap)
    End Sub

    ' ========================================================
    ' PENCARIAN PRODUK, KERANJANG, DAN PEMBAYARAN
    ' ========================================================
    ' ---------- Keranjang & pembayaran ----------
    Private Sub CariEnter(s As Object, e As KeyEventArgs)
        If e.KeyCode <> Keys.Enter Then Return
        e.SuppressKeyPress = True
        Dim kode = txtCari.Text.Trim()
        Dim p = db.DaftarProduk.FirstOrDefault(Function(x) x.Kode <> "" AndAlso x.Kode = kode)
        If p Is Nothing AndAlso gProduk.Rows.Count > 0 Then p = TryCast(gProduk.Rows(0).DataBoundItem, Produk)
        If p Is Nothing Then Return
        Tambah(p)
        txtCari.Clear()
    End Sub

    Private Sub Tambah(p As Produk)
        Dim it = keranjang.FirstOrDefault(Function(x) x.ProdukId = p.Id)
        If (If(it Is Nothing, 0, it.Qty)) >= p.Stok Then
            MessageBox.Show("Stok " & p.Nama & " tidak cukup.", "Stok habis", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If
        If it Is Nothing Then
            keranjang.Add(New ItemTrx With {.ProdukId = p.Id, .Nama = p.Nama, .Harga = p.Harga, .Qty = 1})
        Else
            it.Qty += 1
            keranjang.ResetBindings()
        End If
        UpdateTotal()
    End Sub

    Private Sub UbahQty(delta As Integer)
        If gCart.CurrentRow Is Nothing Then Return
        Dim it = CType(gCart.CurrentRow.DataBoundItem, ItemTrx)
        Dim p = db.DaftarProduk.FirstOrDefault(Function(x) x.Id = it.ProdukId)
        If delta > 0 Then
            If p Is Nothing OrElse it.Qty >= p.Stok Then
                Beep()
                Return
            End If
            it.Qty += 1
        ElseIf delta = -1 AndAlso it.Qty > 1 Then
            it.Qty -= 1
        Else
            keranjang.Remove(it)
        End If
        keranjang.ResetBindings()
        UpdateTotal()
    End Sub

    Private Sub Kosongkan()
        keranjang.Clear()
        nDiskon.Value = 0
        nBayar.Value = 0
        UpdateTotal()
    End Sub

    Private Function Hitung() As (Subtotal As Decimal, Diskon As Decimal, Ppn As Decimal, Total As Decimal)
        Dim s As Decimal = keranjang.Sum(Function(i) i.Subtotal)
        Dim d As Decimal = Math.Min(nDiskon.Value, s)
        Dim p As Decimal = Math.Round((s - d) * db.Pengaturan.PpnPersen / 100D, 0, MidpointRounding.AwayFromZero)
        Return (s, d, p, s - d + p)
    End Function

    Private Sub UpdateTotal()
        Dim h = Hitung()
        lblSub.Text = Rp(h.Subtotal)
        lblPpn.Text = If(db.Pengaturan.PpnPersen > 0, "(" & db.Pengaturan.PpnPersen.ToString("0.##", Budaya) & "%)  " & Rp(h.Ppn), "-")
        lblTotal.Text = Rp(h.Total)
        Dim k = nBayar.Value - h.Total
        lblKembali.Text = If(k >= 0, Rp(k), "Kurang " & Rp(-k))
        lblKembali.ForeColor = If(k >= 0, Color.Teal, Color.Firebrick)
        btnBayar.Enabled = keranjang.Count > 0 AndAlso k >= 0
    End Sub

    Private Sub ProsesBayar()
        Dim h = Hitung()
        If keranjang.Count = 0 OrElse nBayar.Value < h.Total Then Return
        Dim t As New Transaksi With {
            .Nomor = "TRX" & Now.ToString("yyMMddHHmmss"), .Waktu = Now,
            .Items = keranjang.Select(Function(i) New ItemTrx With {.ProdukId = i.ProdukId, .Nama = i.Nama, .Harga = i.Harga, .Qty = i.Qty}).ToList(),
            .Subtotal = h.Subtotal, .Diskon = h.Diskon, .Ppn = h.Ppn, .PpnPersen = db.Pengaturan.PpnPersen, .Total = h.Total, .Bayar = nBayar.Value, .Kembali = nBayar.Value - h.Total}
        For Each i In t.Items
            Dim pid = i.ProdukId
            Dim p = db.DaftarProduk.FirstOrDefault(Function(x) x.Id = pid)
            If p IsNot Nothing Then p.Stok -= i.Qty
        Next
        db.DaftarTransaksi.Add(t)
        Store.Simpan(db)
        Kosongkan()
        RefreshSemua()
        TampilStruk(t)
    End Sub

    ' ========================================================
    ' PEMBUATAN, TAMPILAN, DAN CETAK STRUK
    ' ========================================================
    ' ---------- Struk ----------
    Private Function Kolom(kiri As String, kanan As String) As String
        Dim w = 32 - kanan.Length
        If kiri.Length >= w Then kiri = kiri.Substring(0, w - 1)
        Return kiri.PadRight(w) & kanan
    End Function

    Private Function Bungkus(teks As String) As List(Of String)
        Dim hasil As New List(Of String)
        For Each para In teks.Replace(vbCrLf, vbLf).Split(ControlChars.Lf)
            If para.Trim() = "" Then
                hasil.Add("")
                Continue For
            End If
            Dim baris As String = ""
            For Each kata In para.Split(" "c)
                If kata = "" Then Continue For
                If kata.Length > 32 Then kata = kata.Substring(0, 32)
                If baris <> "" AndAlso baris.Length + 1 + kata.Length > 32 Then
                    hasil.Add(baris.PadLeft((32 + baris.Length) \ 2))
                    baris = kata
                Else
                    baris = If(baris = "", kata, baris & " " & kata)
                End If
            Next
            If baris <> "" Then hasil.Add(baris.PadLeft((32 + baris.Length) \ 2))
        Next
        Return hasil
    End Function

    Private Function BuatStruk(t As Transaksi) As String
        Dim sb As New StringBuilder
        Dim nm = db.Pengaturan.Nama
        sb.AppendLine(nm.PadLeft(Math.Min(32, (32 + nm.Length) \ 2)))
        If db.Pengaturan.Alamat <> "" Then
            Dim al = db.Pengaturan.Alamat
            If al.Length > 32 Then al = al.Substring(0, 32)
            sb.AppendLine(al.PadLeft((32 + al.Length) \ 2))
        End If
        sb.AppendLine(t.Waktu.ToString("dd/MM/yyyy HH:mm"))
        sb.AppendLine(t.Nomor)
        sb.AppendLine(New String("-"c, 32))
        For Each i In t.Items
            sb.AppendLine(i.Nama)
            sb.AppendLine(Kolom("  " & i.Qty & " x " & N(i.Harga), N(i.Subtotal)))
        Next
        sb.AppendLine(New String("-"c, 32))
        sb.AppendLine(Kolom("Subtotal", N(t.Subtotal)))
        If t.Diskon > 0 Then sb.AppendLine(Kolom("Diskon", "-" & N(t.Diskon)))
        If t.Ppn > 0 Then sb.AppendLine(Kolom("PPN " & t.PpnPersen.ToString("0.##", Budaya) & "%", N(t.Ppn)))
        sb.AppendLine(Kolom("TOTAL", N(t.Total)))
        sb.AppendLine(Kolom("Tunai", N(t.Bayar)))
        sb.AppendLine(Kolom("Kembali", N(t.Kembali)))
        sb.AppendLine(New String("-"c, 32))
        For Each teksBaris In Bungkus(db.Pengaturan.Catatan)
            sb.AppendLine(teksBaris)
        Next
        Return sb.ToString()
    End Function

    Private Sub TampilStruk(t As Transaksi)
        Dim teks = BuatStruk(t)
        Using f As New Form With {.Text = "Struk " & t.Nomor, .ClientSize = New Size(380, 520), .StartPosition = FormStartPosition.CenterParent,
                                  .FormBorderStyle = FormBorderStyle.FixedDialog, .MaximizeBox = False, .MinimizeBox = False}
            Dim tb As New TextBox With {.Multiline = True, .ReadOnly = True, .Dock = DockStyle.Fill,
                                        .Font = New Font("Consolas", 10), .Text = teks, .BackColor = Color.White}
            Dim btn As New Button With {.Text = "Cetak struk", .Dock = DockStyle.Bottom, .Height = 40}
            AddHandler btn.Click, Sub() Cetak(teks)
            f.Controls.Add(tb)
            If logo IsNot Nothing Then
                f.Controls.Add(New PictureBox With {.Image = logo, .Dock = DockStyle.Top, .Height = 70, .SizeMode = PictureBoxSizeMode.Zoom})
            End If
            f.Controls.Add(btn)
            tb.Select(0, 0)
            f.ShowDialog(Me)
        End Using
    End Sub

    Private Sub Cetak(teks As String)
        Dim doc As New PrintDocument
        AddHandler doc.PrintPage, Sub(s, e)
                                      Dim y As Single = 10
                                      If logo IsNot Nothing Then
                                          Dim lh As Single = 60
                                          e.Graphics.DrawImage(logo, 10, y, CSng(logo.Width * lh / logo.Height), lh)
                                          y += lh + 8
                                      End If
                                      e.Graphics.DrawString(teks, New Font("Consolas", 9), Brushes.Black, 10, y)
                                  End Sub
        Using dlg As New PrintPreviewDialog With {.Document = doc, .Width = 520, .Height = 720}
            dlg.ShowDialog(Me)
        End Using
    End Sub

    ' ========================================================
    ' MANAGEMENT PRODUK: TAMBAH, UBAH, HAPUS
    ' ========================================================
    Private Function FormProduk(p As Produk) As Boolean
        Dim hasil = False
        Using f As New Form With {.Text = If(p.Id = 0, "Tambah produk", "Ubah produk"), .ClientSize = New Size(360, 290),
                                  .StartPosition = FormStartPosition.CenterParent, .FormBorderStyle = FormBorderStyle.FixedDialog,
                                  .MaximizeBox = False, .MinimizeBox = False}
            Dim tKode As New TextBox With {.Text = p.Kode}
            Dim tNama As New TextBox With {.Text = p.Nama}
            Dim cKat As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDown, .Text = p.Kategori}
            cKat.Items.AddRange(KategoriAda())
            Dim nHarga As New NumericUpDown With {.Maximum = 1000000000, .ThousandsSeparator = True, .Value = p.Harga}
            Dim nStok As New NumericUpDown With {.Maximum = 1000000, .Value = p.Stok}
            Dim nama = {"Kode / barcode", "Nama produk", "Kategori", "Harga (Rp)", "Stok"}
            Dim isi As Control() = {tKode, tNama, cKat, nHarga, nStok}
            For i = 0 To 4
                f.Controls.Add(New Label With {.Text = nama(i), .Left = 16, .Top = 24 + i * 44, .AutoSize = True})
                isi(i).SetBounds(140, 20 + i * 44, 200, 28)
                f.Controls.Add(isi(i))
            Next
            Dim ok As New Button With {.Text = "Simpan", .Left = 240, .Top = 244, .Width = 100, .Height = 32}
            AddHandler ok.Click, Sub()
                                     If tNama.Text.Trim() = "" OrElse cKat.Text.Trim() = "" Then
                                         MessageBox.Show("Nama produk dan kategori wajib diisi.", "Data belum lengkap")
                                         Return
                                     End If
                                     p.Kode = tKode.Text.Trim()
                                     p.Nama = tNama.Text.Trim()
                                     p.Kategori = cKat.Text.Trim()
                                     p.Harga = nHarga.Value
                                     p.Stok = CInt(nStok.Value)
                                     hasil = True
                                     f.Close()
                                 End Sub
            f.Controls.Add(ok)
            f.AcceptButton = ok
            f.ShowDialog(Me)
        End Using
        Return hasil
    End Function

    Private Function ProdukTerpilih() As Produk
        Return TryCast(gMaster.CurrentRow?.DataBoundItem, Produk)
    End Function

    Private Sub TambahProduk()
        Dim p As New Produk
        If Not FormProduk(p) Then Return
        p.Id = If(db.DaftarProduk.Count = 0, 1, db.DaftarProduk.Max(Function(x) x.Id) + 1)
        db.DaftarProduk.Add(p)
        Store.Simpan(db)
        RefreshSemua()
    End Sub

    Private Sub UbahProduk()
        Dim p = ProdukTerpilih()
        If p Is Nothing Then Return
        If FormProduk(p) Then
            Store.Simpan(db)
            RefreshSemua()
        End If
    End Sub

    Private Sub HapusProduk()
        Dim p = ProdukTerpilih()
        If p Is Nothing Then Return
        If MessageBox.Show("Hapus produk '" & p.Nama & "'? Riwayat transaksi tetap tersimpan.", "Konfirmasi",
                           MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return
        db.DaftarProduk.Remove(p)
        For Each it In keranjang.Where(Function(x) x.ProdukId = p.Id).ToList()
            keranjang.Remove(it)
        Next
        Store.Simpan(db)
        RefreshSemua()
    End Sub

    ' ========================================================
    ' MELIHAT DAN MENGEKSPOR LAPORAN
    ' ========================================================
    ' ---------- Laporan ----------
    Private Sub LihatStruk()
        Dim r = TryCast(gLap.CurrentRow?.DataBoundItem, BarisLap)
        If r Is Nothing Then Return
        TampilStruk(db.DaftarTransaksi.First(Function(t) t.Nomor = r.Nomor))
    End Sub

    Private Sub EksporCsv()
        Using dlg As New SaveFileDialog With {.Filter = "CSV|*.csv", .FileName = "laporan-" & dtp.Value.ToString("yyyyMMdd") & ".csv"}
            If dlg.ShowDialog(Me) <> DialogResult.OK Then Return
            Dim q = Function(s As String) """" & s.Replace("""", """""") & """"
            Dim sb As New StringBuilder("Nomor,Waktu,Item,Subtotal,Diskon,PPN,Total,Bayar,Kembali" & vbCrLf)
            For Each t In db.DaftarTransaksi.Where(Function(x) x.Waktu.Date = dtp.Value.Date)
                sb.AppendLine(String.Join(",", {q(t.Nomor), q(t.Waktu.ToString("yyyy-MM-dd HH:mm")),
                    q(String.Join("; ", t.Items.Select(Function(i) i.Qty & "x " & i.Nama))),
                    t.Subtotal, t.Diskon, t.Ppn, t.Total, t.Bayar, t.Kembali}))
            Next
            File.WriteAllText(dlg.FileName, sb.ToString(), New UTF8Encoding(True))
        End Using
    End Sub
End Class
