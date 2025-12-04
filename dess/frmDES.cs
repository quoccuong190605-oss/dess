using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MaHoaDES
{
    public partial class frmDES : Form
    {
        bool isHide = false;

        // Khai báo CheckBox để bật/tắt thuật toán mới
        CheckBox chkAdvancedMode;

        public frmDES()
        {
            InitializeComponent();

            // TẠO CHECKBOX BẰNG CODE (để bạn dễ dàng kiểm chứng)
            chkAdvancedMode = new CheckBox();
            chkAdvancedMode.Text = "Sử dụng Thuật toán Riêng + DES";
            chkAdvancedMode.AutoSize = true;
            chkAdvancedMode.Location = new Point(158, 235); // Vị trí nằm dưới ô Key
            chkAdvancedMode.ForeColor = Color.Red;
            chkAdvancedMode.Font = new Font("Microsoft Sans Serif", 9F, FontStyle.Bold);
            chkAdvancedMode.Checked = true; // Mặc định là bật

            // Thêm vào Form
            this.Controls.Add(chkAdvancedMode);
        }

        // ==========================================================
        // PHẦN 1: THUẬT TOÁN RIÊNG (CUSTOM ALGORITHM)
        // ==========================================================

        private string CustomEncrypt(string plainText, string key)
        {
            byte[] textBytes = Encoding.UTF8.GetBytes(plainText);
            byte[] keyBytes = Encoding.UTF8.GetBytes(key);
            byte[] resultBytes = new byte[textBytes.Length];

            for (int i = 0; i < textBytes.Length; i++)
            {
                byte k = keyBytes[i % keyBytes.Length];
                // Biến đổi: (XOR Key) + 5
                int value = (textBytes[i] ^ k) + 5;
                resultBytes[i] = (byte)value;
            }
            return Convert.ToBase64String(resultBytes);
        }

        private string CustomDecrypt(string cipherText, string key)
        {
            byte[] cipherBytes = Convert.FromBase64String(cipherText);
            byte[] keyBytes = Encoding.UTF8.GetBytes(key);
            byte[] resultBytes = new byte[cipherBytes.Length];

            for (int i = 0; i < cipherBytes.Length; i++)
            {
                byte k = keyBytes[i % keyBytes.Length];
                // Giải mã: (Trừ 5) XOR Key
                int value = (cipherBytes[i] - 5);
                if (value < 0) value += 256;
                resultBytes[i] = (byte)(value ^ k);
            }
            return Encoding.UTF8.GetString(resultBytes);
        }

        // ==========================================================
        // PHẦN 2: THUẬT TOÁN DES (CHUẨN)
        // ==========================================================

        private string EncryptDES(string plainText, string key)
        {
            if (key.Length < 8) key = key.PadRight(8, '0');
            key = key.Substring(0, 8);

            byte[] keyBytes = Encoding.UTF8.GetBytes(key);
            byte[] ivBytes = keyBytes;

            using (DESCryptoServiceProvider des = new DESCryptoServiceProvider())
            {
                des.Key = keyBytes;
                des.IV = ivBytes;
                des.Mode = CipherMode.CBC;
                des.Padding = PaddingMode.PKCS7;

                byte[] inputBytes = Encoding.UTF8.GetBytes(plainText);
                using (MemoryStream ms = new MemoryStream())
                {
                    using (CryptoStream cs = new CryptoStream(ms, des.CreateEncryptor(), CryptoStreamMode.Write))
                    {
                        cs.Write(inputBytes, 0, inputBytes.Length);
                        cs.FlushFinalBlock();
                        return Convert.ToBase64String(ms.ToArray());
                    }
                }
            }
        }

        private string DecryptDES(string cipherText, string key)
        {
            if (key.Length < 8) key = key.PadRight(8, '0');
            key = key.Substring(0, 8);

            byte[] keyBytes = Encoding.UTF8.GetBytes(key);
            byte[] ivBytes = keyBytes;

            using (DESCryptoServiceProvider des = new DESCryptoServiceProvider())
            {
                des.Key = keyBytes;
                des.IV = ivBytes;
                des.Mode = CipherMode.CBC;
                des.Padding = PaddingMode.PKCS7;

                try
                {
                    byte[] cipherBytes = Convert.FromBase64String(cipherText);
                    using (MemoryStream ms = new MemoryStream())
                    {
                        using (CryptoStream cs = new CryptoStream(ms, des.CreateDecryptor(), CryptoStreamMode.Write))
                        {
                            cs.Write(cipherBytes, 0, cipherBytes.Length);
                            cs.FlushFinalBlock();
                            return Encoding.UTF8.GetString(ms.ToArray());
                        }
                    }
                }
                catch
                {
                    throw;
                }
            }
        }

        // ==========================================================
        // PHẦN 3: XỬ LÝ SỰ KIỆN (ĐÃ CẬP NHẬT KIỂM TRA CHECKBOX)
        // ==========================================================

        private void btnEncrypt_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtPlain.Text))
            {
                MessageBox.Show("Vui lòng nhập Plain Text!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (string.IsNullOrEmpty(txtKey.Text))
            {
                MessageBox.Show("Vui lòng nhập Key!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                string textToEncrypt = txtPlain.Text;

                // KIỂM TRA: Nếu checkbox được tích, chạy qua thuật toán riêng trước
                if (chkAdvancedMode.Checked)
                {
                    textToEncrypt = CustomEncrypt(textToEncrypt, txtKey.Text);
                }

                // Sau đó mới chạy DES
                string finalCipher = EncryptDES(textToEncrypt, txtKey.Text);
                txtCipher.Text = finalCipher;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi mã hóa: " + ex.Message);
            }
        }

        private void btnDecrypt_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtCipher.Text) || string.IsNullOrEmpty(txtKey.Text))
            {
                MessageBox.Show("Cần có Cipher Text và Key để giải mã!", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            try
            {
                // Bước 1: Luôn giải mã DES trước
                string decryptedText = DecryptDES(txtCipher.Text, txtKey.Text);

                // KIỂM TRA: Nếu checkbox được tích, giải mã tiếp lớp thuật toán riêng
                if (chkAdvancedMode.Checked)
                {
                    decryptedText = CustomDecrypt(decryptedText, txtKey.Text);
                }

                txtPlain.Text = decryptedText;
            }
            catch
            {
                MessageBox.Show("Lỗi giải mã! Key sai hoặc sai chế độ thuật toán.", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ==========================================================
        // PHẦN 4: CÁC CHỨC NĂNG PHỤ TRỢ (GIỮ NGUYÊN)
        // ==========================================================

        private void btnHide_Click(object sender, EventArgs e)
        {
            if (isHide == false)
            {
                txtKey.PasswordChar = '*';
                btnHide.Text = "Show";
                isHide = true;
            }
            else
            {
                txtKey.PasswordChar = '\0';
                btnHide.Text = "Hide";
                isHide = false;
            }
        }

        private void btnWrite_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtCipher.Text))
            {
                MessageBox.Show("Không có dữ liệu để ghi file!", "Thông báo");
                return;
            }

            SaveFileDialog sfd = new SaveFileDialog();
            sfd.Filter = "Text Files (*.txt)|*.txt|All Files (*.*)|*.*";
            sfd.FileName = "cipher.txt";

            if (sfd.ShowDialog() == DialogResult.OK)
            {
                File.WriteAllText(sfd.FileName, txtCipher.Text);
                MessageBox.Show("Đã ghi file thành công tại: " + sfd.FileName);
            }
        }

        private void btnResetKey_Click(object sender, EventArgs e)
        {
            txtKey.Text = string.Empty;
            txtKey.Focus();
        }

        private void btnGenKey_Click(object sender, EventArgs e)
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
            Random random = new Random();
            string randomKey = new string(Enumerable.Repeat(chars, 8)
              .Select(s => s[random.Next(s.Length)]).ToArray());

            txtKey.Text = randomKey;
        }

        private void btnOpen_Click(object sender, EventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog();
            ofd.Filter = "Text Files (*.txt)|*.txt|All Files (*.*)|*.*";

            if (ofd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    txtPlain.Text = File.ReadAllText(ofd.FileName);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Không thể đọc file: " + ex.Message);
                }
            }
        }

        private void btnClear_Click(object sender, EventArgs e)
        {
            txtPlain.Clear();
            txtCipher.Clear();
            txtKey.Clear();
            txtPlain.Focus();
        }

        private void btnCopy_Click(object sender, EventArgs e)
        {
            if (!string.IsNullOrEmpty(txtCipher.Text))
            {
                Clipboard.SetText(txtCipher.Text);
                MessageBox.Show("Đã copy Cipher Text vào bộ nhớ tạm!", "Thông báo");
            }
        }

        private void btnExit_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }
    }
}