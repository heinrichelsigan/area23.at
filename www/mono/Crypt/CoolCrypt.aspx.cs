using Area23.At.Framework.Library.Crypt.Cipher;
using Area23.At.Framework.Library.Crypt.EnDeCoding;
using Area23.At.Framework.Library.Crypt.Hash;
using Area23.At.Framework.Library.Static;
using Area23.At.Framework.Library.Util;
using Area23.At.Framework.Library.Zfx;
using Area23.At.Mono.App_Data;
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Security.Cryptography;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;


namespace Area23.At.Mono.Crypt
{

    /// <summary>
    /// CoolCrypt is En-/De-cryption pipeline page 
    /// Former hash inside crypted bytestream is removed
    /// Feature to encrypt and decrypt simple plain text or files
    /// </summary>
    public partial class CoolCrypt : UIPage
    {

        KeyHash keyHash = KeyHash.Hex;
        CipherMode2 cmode2 = DefaultCipherMode2;
        EncodingType encType = EncodingType.Base64;
        ZipType zipType = ZipType.None;
        CipherEnum[] pipeAlgortihms = new CipherEnum[0];
        CipherPipe cipherPipe;
        string key = "", hash = "";

        /// <summary>
        /// Page_Load
        /// </summary>
        /// <param name="sender">object sender</param>
        /// <param name="e">EventArgs e</param>
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!Page.IsPostBack)
            {
                if ((Session[Constants.AES_ENVIROMENT_KEY] != null) && !string.IsNullOrEmpty((string)Session[Constants.AES_ENVIROMENT_KEY]) &&
                    (((string)Session[Constants.AES_ENVIROMENT_KEY]).Length > 3))
                {
                    Reset_TextBox_IV((string)Session[Constants.AES_ENVIROMENT_KEY]);
                }
                else
                {
                    string keyText = Request.UserHostName;
                    if (string.IsNullOrEmpty(keyText) || keyText.Length < 5)
                        keyText = Request.UserHostAddress;
                    if (!string.IsNullOrEmpty(keyText) && keyText.Length > 3)
                    {
                        this.TextBox_Key.Text = keyText;
                        Reset_TextBox_IV(keyText);
                    }
                }
                Session[Constants.PIPE_LAST_OPERATION] = "void";
                SetBackgroundPicture("../res/img/crypt/AesImproveBG.gif", Color.Black);
            }

            if ((Request.Files != null && Request.Files.Count > 0) || (!string.IsNullOrEmpty(oFile.Value)))
            {
                UploadFile(oFile.PostedFile);
            }

        }

        #region page_events

        /// <summary>
        /// TextBox_Key_TextChanged - fired on <see cref="TextBox_Key"/> TextChanged event
        /// </summary>
        /// <param name="sender">object sender</param>
        /// <param name="e">EventArgs e</param>
        [Obsolete("TextBox_Key_TextChanged is fully deprectated, because no autopostback anymore", false)]
        protected void TextBox_Key_TextChanged(object sender, EventArgs e)
        {
            Reset_TextBox_IV(this.TextBox_Key.Text);

            this.TextBox_IV.BorderColor = Color.GreenYellow;
            this.TextBox_IV.ForeColor = Color.DarkOliveGreen;
            this.TextBox_IV.BorderStyle = BorderStyle.Dotted;
            this.TextBox_IV.BorderWidth = 1;

            SetBackgroundPicture("../res/img/crypt/AesImproveBG.gif", Color.DarkOliveGreen);
        }


        /// <summary>
        /// Saves current email address as crypt key inside that asp Session
        /// </summary>
        /// <param name="sender">object sender</param>
        /// <param name="e">EventArgs e</param>
        protected void Button_Key_Click(object sender, EventArgs e)
        {
            if (!string.IsNullOrEmpty(this.TextBox_Key.Text) && this.TextBox_Key.Text.Length > 1)
            {
                Session[Constants.AES_ENVIROMENT_KEY] = this.TextBox_Key.Text;
            }
        }

        /// <summary>
        /// Clear encryption pipeline
        /// </summary>
        /// <param name="sender">object sender</param>
        /// <param name="e">EventArgs e</param>
        protected void Button_Clear_Click(object sender, EventArgs e)
        {
            this.TextBox_Encryption.Text = "";
            this.TextBox_IV.Text = "";
            this.TextBox_Key.Text = Constants.AUTHOR_EMAIL;
            // this.Ra.SelectedValue = KeyHash.Hex.ToString();
            this.TextBoxSource.Text = "";
            this.TextBoxDestionation.Text = "";
            Session[Constants.PIPE_LAST_OPERATION] = "clear";
            ResetVisibleDivs();

            if ((Session[Constants.AES_ENVIROMENT_KEY] != null))
                Session.Remove(Constants.AES_ENVIROMENT_KEY);

            SetBackgroundPicture("../res/img/crypt/AesImproveBG.gif", Color.Black);
        }

        /// <summary>
        /// Button_Hash_Click sets hash from key and fills pipeline
        /// </summary>
        /// <param name="sender">object sender</param>
        /// <param name="e">EventArgs e</param>
        protected void Button_Hash_Click(object sender, EventArgs e)
        {
            if (!string.IsNullOrEmpty(this.TextBox_Key.Text) && this.TextBox_Key.Text.Length > 0)
                Reset_TextBox_IV(this.TextBox_Key.Text);
            else
                this.TextBox_IV.Text = "";
        }

        /// <summary>
        /// RadioButtonList_Hash_ParameterChanged changes key hashing method
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        protected void HashKeyRadioButtonList_ParameterChanged(object sender, EventArgs e)
        {
            if (sender != null && sender is RadioButtonList radios &&
                    !Enum.TryParse<KeyHash>(radios.SelectedValue, out keyHash))
            {
                keyHash = KeyHash.Hex;
                this.RadioButtonList_Hash.SelectedKeyHashValue = keyHash.ToString();
            }
            Button_Hash_Click(sender, e);
            SetCipherPipeOnChangeControl(sender, e);
        }


        /// <summary>
        /// Add encryption alog to encryption pipeline
        /// </summary>
        /// <param name="sender">object sender</param>
        /// <param name="e">EventArgs e</param>
        protected void ImageButton_Add_Click(object sender, EventArgs e)
        {
            pipeAlgortihms = CipherEnumExtensions.ParsePipeText(this.TextBox_Encryption.Text);
            if (pipeAlgortihms != null && pipeAlgortihms.Length > 8)
            {
                uploadResult.Text = "Max 8 algorithms in pipeline allowed!";
                uploadResult.Visible = true;
                return; 
            }
            uploadResult.Text = "";
            Session[Constants.PIPE_LAST_OPERATION] = "void";

            foreach (string cryptName in Enum.GetNames(typeof(CipherEnum)))
            {                
                if (!string.IsNullOrEmpty(cryptName) && cryptName != "None")
                {
                    if (DropDownList_Cipher.SelectedValue.ToString() == cryptName)
                    {
                        string addChiffre = DropDownList_Cipher.SelectedValue.ToString() + ";";
                        this.TextBox_Encryption.Text += addChiffre;
                        this.TextBox_Encryption.BorderStyle = BorderStyle.Double;

                        SetBackgroundPicture("../res/img/crypt/AesImproveBG.gif", Color.DarkGray);
                        break;
                    }
                }
            }

            if (!Enum.TryParse<CipherMode2>(this.DropDownList_CipherMode.SelectedValue, out cmode2))
                cmode2 = DefaultCipherMode2;
            
            pipeAlgortihms = CipherEnumExtensions.ParsePipeText(this.TextBox_Encryption.Text);
            if (pipeAlgortihms != null && pipeAlgortihms.Length > 0)
            {
                cipherPipe = new CipherPipe(pipeAlgortihms, 8, encType, zipType, keyHash, cmode2);
                SetCipherPipeImage(cipherPipe, false);
                return;
            }
            
            // TODO: SetCipherPipeOnChangeControl(sender, e);
        }

        /// <summary>
        /// Button_SetPipe_Click sets encryption pipeline only from <see cref="TextBox_Key"/>
        /// </summary>
        /// <param name="sender">object sender</param>
        /// <param name="e">EventArgs e</param>
        protected void Button_SetPipe_Click(object sender, EventArgs e)
        {
            bool useSteamCiphers = false;
            if (!string.IsNullOrEmpty(this.TextBox_Key.Text) && this.TextBox_Key.Text.Length > 0)
            {
                Reset_TextBox_IV(this.TextBox_Key.Text);
                key = TextBox_Key.Text;
                hash = TextBox_IV.Text;
                useSteamCiphers = this.CheckBox_StreamCipher.Checked;

                this.TextBox_Encryption.Text = string.Empty;
                cipherPipe = new CipherPipe(key, hash, encType, zipType, keyHash, cmode2, useSteamCiphers);
                foreach (CipherEnum cipher in cipherPipe.InPipe)
                {
                    this.TextBox_Encryption.Text += cipher.ToString() + ";";
                }
                SetCipherPipeImage(cipherPipe, false);

                Session[Constants.PIPE_LAST_OPERATION] = "set";
                ((EncodeMaster)(this.Master)).SetInfoMsg("CryptPipe set.", Severity.Info);
                ((Area23)((this.Master).Master)).SetInfoMsg("CryptPipe set.", Severity.Info);

                SetBackgroundPicture("../res/img/crypt/AesImproveBGWithPipe.gif", Color.DarkOliveGreen);
            }
        }

        /// <summary>
        /// Button_HashPipe_Click hashes CipherPipe by setting <see cref="TextBox_Encryption"/> 
        /// driven primary by hash and secondary by key
        /// </summary>
        /// <param name="sender">object sender</param>
        /// <param name="e">EventArgs e</param>
        protected void Button_HashPipe_Click(object sender, EventArgs e)
        {
            bool useSteamCiphers = false;
            if (!string.IsNullOrEmpty(this.TextBox_Key.Text) && this.TextBox_Key.Text.Length > 0)
            {
                Reset_TextBox_IV(this.TextBox_Key.Text);
                key = TextBox_Key.Text;
                hash = TextBox_IV.Text;
                useSteamCiphers = this.CheckBox_StreamCipher.Checked;

                this.TextBox_Encryption.Text = string.Empty;
                cipherPipe = new CipherPipe(hash, key, encType, zipType, keyHash, cmode2, useSteamCiphers);
                foreach (CipherEnum cipher in cipherPipe.InPipe)
                {
                    this.TextBox_Encryption.Text += cipher.ToString() + ";";
                }
                SetCipherPipeImage(cipherPipe, false);
                Session[Constants.PIPE_LAST_OPERATION] = "hash";

                ((EncodeMaster)(this.Master)).SetInfoMsg("CioherPipe hashed!", Severity.Info);
                ((Area23)((this.Master).Master)).SetInfoMsg("CioherPipe hashed!", Severity.Info);

                SetBackgroundPicture("../res/img/crypt/AesImproveBGWithPipe.gif", Color.Coral);
            }        
        }


        protected void CheckBox_StreamCipher_CheckedChanged(object sender, EventArgs e)
        {
            Session[Constants.PIPE_USE_STREAMCIPHERS] = this.CheckBox_StreamCipher.Checked;
            string lastAction = "void";

            if ((Session[Constants.PIPE_LAST_OPERATION] != null) && !string.IsNullOrEmpty((string)Session[Constants.PIPE_LAST_OPERATION]))
            {
                lastAction = (string)Session[Constants.PIPE_LAST_OPERATION];
            }
            switch (lastAction)
            {
                case "set":
                    Button_SetPipe_Click(sender, e);
                    break;
                case "hash":
                    Button_HashPipe_Click(sender, e);
                    break;
                case "void":
                case "clear":
                default:
                    break;
            }
        }

        protected void ImageButton_Delete_Click(object sender, EventArgs e)
        {
            TextBox_Encryption.Text = "";
            ResetVisibleDivs();
            Session[Constants.PIPE_LAST_OPERATION] = "void";
            Reset_TextBox_IV(this.TextBox_Key.Text);            
        }

        /// <summary>
        /// DropDownList_CipherMode_SelectedIndexChanged changes <see cref="CipherMode2"/> for <see cref="CipherPipe"/> <seealso cref="cipherPipe"/>
        /// </summary>
        /// <param name="sender">object sender</param>
        /// <param name="e">EventArgs e</param>
        protected void DropDownList_CipherMode_SelectedIndexChanged(object sender, EventArgs e)
        {
            // if (this.DropDownList_CipherMode.SelectedValue.ToLowerInvariant() == "ecb")
            if (!Enum.TryParse<CipherMode2>(this.DropDownList_CipherMode.SelectedValue, out cmode2))
            {
                cmode2 = DefaultCipherMode2;
                this.DropDownList_CipherMode.SelectedIndex = 2;
            }

            SetCipherPipeOnChangeControl(sender, e);
        }


        /// <summary>
        /// DropDownList_Zip_SelectedIndexChanged changes <see cref="ZipType"/> for <see cref="CipherPipe"/> <seealso cref="cipherPipe"/> 
        /// </summary>
        /// <param name="sender">object sender</param>
        /// <param name="e">EventArgs e</param>
        protected void DropDownList_Zip_SelectedIndexChanged(object sender, EventArgs e)
        {
            // if (this.DropDownList_CipherMode.SelectedValue.ToLowerInvariant() == "ecb")
            if (!Enum.TryParse<ZipType>(this.DropDownList_Zip.SelectedValue, out zipType))
            {
                zipType = ZipType.None;
                this.DropDownList_Zip.SelectedIndex = 0;
            }

            SetCipherPipeOnChangeControl(sender, e);
        }

        /// <summary>
        /// Fired, when DropDownList_Encoding_SelectedIndexChanged
        /// </summary>
        /// <param name="sender">object sender</param>
        /// <param name="e">EventArgs e</param>
        protected void DropDownList_Encoding_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (this.DropDownList_Encoding.SelectedValue.ToLowerInvariant() == "none")
            {
                this.CheckBox_Encode.Checked = false;
                this.CheckBox_Encode.Enabled = false;
            }
            else if (!this.CheckBox_Encode.Enabled)
            {
                CheckBox_Encode.Enabled = true;
                CheckBox_Encode.Checked = true;
            }

            if (!Enum.TryParse<EncodingType>(this.DropDownList_Encoding.SelectedValue, out encType))
            {
                this.DropDownList_Encoding.SelectedIndex = 5;
                encType = EncodingType.Base64;
                this.DropDownList_Encoding.SelectedValue = encType.ToString();
            }

            SetCipherPipeOnChangeControl(sender, e);
        }



        /// <summary>
        /// ButtonEncryptFile_Click
        /// </summary>
        /// <param name="sender">object sender</param>
        /// <param name="e">EventArgs e</param>
        protected void Button_EncryptFile_Click(object sender, EventArgs e)
        {            
            if (SpanLeftFile.Visible && aUploaded.HRef.Contains(Constants.OUT_DIR) && !string.IsNullOrEmpty(imgIn.Alt))
            {
                string filePath = LibPaths.SystemDirOutPath + imgIn.Alt;
                if (System.IO.File.Exists(filePath))
                {
                    EnDeCryptFile(null, true, filePath);
                    // EnDeCryptUploadFile(null, true, filePath);
                    return;
                }
            }

            if (Request.Files != null && Request.Files.Count > 0)
                EnDeCryptFile(Request.Files[0], true);
        }

        /// <summary>
        /// ButtonDecryptFile_Click
        /// </summary>
        /// <param name="sender">object sender</param>
        /// <param name="e">EventArgs e</param>
        protected void Button_DecryptFile_Click(object sender, EventArgs e)
        {            
            if (SpanLeftFile.Visible && aUploaded.HRef.Contains(Constants.OUT_DIR) && !string.IsNullOrEmpty(imgIn.Alt))
            {
                string filePath = LibPaths.SystemDirOutPath + imgIn.Alt;
                if (System.IO.File.Exists(filePath))
                {
                    EnDeCryptFile(null, false, filePath);
                    // EnDeCryptUploadFile(null, false, filePath);
                    return;
                }
            }

            if (!string.IsNullOrEmpty(oFile.Value))
            {
                EnDeCryptFile(oFile.PostedFile, false);
                // EnDeCryptUploadFile(oFile.PostedFile, false);
            }
        }

        protected void Button_RandomText_Click(object sender, EventArgs e)
        {
            this.TextBoxSource.Text = Fortune.ExecFortune();
        }

        /// <summary>
        /// ButtonEncrypt_Click fired when ButtonEncrypt for text encryption receives event Click
        /// </summary>
        /// <param name="sender">object sender</param>
        /// <param name="e">EventArgs e</param>
        protected void Button_Encrypt_Click(object sender, EventArgs e)
        {
            Reset_TextBox_IV(this.TextBox_Key.Text);

            if (this.TextBoxSource.Text != null && TextBoxSource.Text.Length > 0)
            {
                ClearPostedFileSession(false);

                cipherPipe = new CipherPipe(pipeAlgortihms, 8, encType, zipType, keyHash, cmode2);

                // None Encoding not possible, because we can't display binary non ASCII data in a TextBox
                if (encType == EncodingType.None || encType == EncodingType.Null)
                {
                    DropDownList_Encoding.SelectedValue = EncodingType.Base64.ToString();
                    encType = EncodingType.Base64; ;
                    CheckBox_Encode.Checked = true;
                    CheckBox_Encode.Enabled = true;
                }

                TextBoxDestionation.Text = cipherPipe.EncrpytTextGoRounds(TextBoxSource.Text,
                    key, hash, encType, zipType, keyHash, cmode2);

                SetCipherPipeImage(cipherPipe, false);

                SetBackgroundPicture("../res/img/crypt/AesBGTextWithPipe.gif", Color.DarkOrange);
                ((EncodeMaster)(this.Master)).SetInfoMsg("Encryption finished!", Severity.Info);
                ((Area23)((this.Master).Master)).SetInfoMsg("Encryption finished!", Severity.Info);
            }
            else
            {
                ((EncodeMaster)(this.Master)).SetInfoMsg("TextBox source is empty!", Severity.Warn);
                ((Area23)((this.Master).Master)).SetInfoMsg("TextBox source is empty!", Severity.Warn);

                this.TextBox_IV.Text = "TextBox source is empty!";
                this.TextBox_IV.ForeColor = Color.BlueViolet;
                this.TextBox_IV.BorderColor = Color.Blue;

                this.TextBoxSource.BorderColor = Color.BlueViolet;
                this.TextBoxSource.BorderStyle = BorderStyle.Dotted;
                this.TextBoxSource.BorderWidth = 2;

                SetBackgroundPicture("../res/img/crypt/AesImproveBGWithPipe.gif", Color.BlueViolet);
            }
        }

        /// <summary>
        /// ButtonDecrypt_Click fired when ButtonDecrypt for text decryption receives event Click
        /// </summary>
        /// <param name="sender">object sender</param>
        /// <param name="e">EventArgs e</param>
        protected void Button_Decrypt_Click(object sender, EventArgs e)
        {
            Reset_TextBox_IV(this.TextBox_Key.Text);    

            if (this.TextBoxSource.Text != null && TextBoxSource.Text.Length > 0)
            {
                ClearPostedFileSession(false);

                if (encType == EncodingType.None || encType == EncodingType.Null)
                {
                    DropDownList_Encoding.SelectedValue = EncodingType.Base64.ToString();
                    encType = EncodingType.Base64;
                    CheckBox_Encode.Checked = true;
                    CheckBox_Encode.Enabled = true;
                }
                
                cipherPipe = new CipherPipe(pipeAlgortihms, 8, encType, zipType, keyHash, cmode2);
                TextBoxDestionation.Text = cipherPipe.DecryptTextRoundsGo(TextBoxSource.Text,
                    key, hash, encType, zipType, keyHash, cmode2);

                SetCipherPipeImage(cipherPipe, true);

                SetBackgroundPicture("../res/img/crypt/AesBGTextWithPipe.gif", Color.DarkOrange);               
                ((EncodeMaster)(this.Master)).SetInfoMsg("Decryption finished!", Severity.Info);
                ((Area23)((this.Master).Master)).SetInfoMsg("Decryption finished!", Severity.Info);
            }
            else
            {
                ((EncodeMaster)(this.Master)).SetInfoMsg("TextBox source is empty!", Severity.Warn);
                ((Area23)((this.Master).Master)).SetInfoMsg("TextBox source is empty!", Severity.Warn);

                this.TextBox_IV.Text = "TextBox source is empty!";
                this.TextBox_IV.ForeColor = Color.BlueViolet;
                this.TextBox_IV.BorderColor = Color.Blue;

                this.TextBoxSource.BorderColor = Color.BlueViolet;
                this.TextBoxSource.BorderStyle = BorderStyle.Dotted;
                this.TextBoxSource.BorderWidth = 2;

                SetBackgroundPicture("../res/img/crypt/AesImproveBGWithPipe.gif", Color.BlueViolet);
            }
        }

        #endregion page_events


        #region file_handling_members 

        /// <summary>
        /// Uploads a http posted file
        /// </summary>
        /// <param name="pfile"><see cref="HttpPostedFile"/></param>
        protected void UploadFile(HttpPostedFile pfile)
        {

            if (pfile != null && (pfile.ContentLength > 0 || pfile.FileName.Length > 0))
            {
                string strFileName = pfile.FileName;
                strFileName = System.IO.Path.GetFileName(strFileName).BeautifyUploadFileNames();
                string strFilePath = LibPaths.SystemDirOutPath + strFileName;

                if (Utils.DenyExtensionInOut(LibPaths.OutAppPath + strFileName))
                {
                    SpanLeftFile.Visible = true;
                    divFileResult.Visible = true;
                    imgIn.Visible = true;
                    aUploaded.Visible = true;
                    imgIn.Src = "../res/img/crypt/file_warning.gif";
                    SpanLabel.Visible = true;
                    uploadResult.Visible = true;
                    uploadResult.Text = "File extension \"" + System.IO.Path.GetExtension(strFilePath) +
                        "\" denied for upload!";

                    return;
                }

                pfile.SaveAs(strFilePath);

                if (System.IO.File.Exists(strFilePath))
                {
                    ResetVisibleDivs();
                    divFileResult.Visible = true;
                    if (Utils.AllowExtensionInOut(LibPaths.OutAppPath + strFileName))
                    {
                        SetBackgroundPicture("../res/img/crypt/file_working.gif", Color.DarkOrange);
                    }
                    else
                    {
                        imgIn.Src = "../res/img/crypt/file_warning.gif";
                        uploadResult.Visible = true;
                        uploadResult.Text = "File ext \"" + System.IO.Path.GetExtension(strFilePath) +
                            "\" might be critically!";
                    }

                    Session[Constants.UPSAVED_FILE] = strFilePath;

                    SpanLabel.Visible = true;
                    SpanLeftFile.Visible = true;
                    SpanRightFile.Visible = false;
                    aUploaded.HRef = LibPaths.OutAppPath + strFileName;
                    imgIn.Alt = strFileName;
                }

            }
        }


        /// <summary>
        /// Encrypts or Decrypts uploaded file
        /// </summary>
        /// <param name="pfile">HttpPostedFile pfile</param>
        /// <param name="crypt">true for encrypt, false for decrypt</param>
        protected void EnDeCryptFile(HttpPostedFile pfile, bool crypt = true, string fileSavedName = "")
        {
            // Get the name of the file that is posted.
            string strFileName = (pfile != null && (pfile.ContentLength > 0 || pfile.FileName.Length > 0)) ?
                pfile.FileName : fileSavedName;
            strFileName = System.IO.Path.GetFileName(strFileName).BeautifyUploadFileNames();
            string strFilePath = LibPaths.SystemDirOutPath + strFileName;

            Reset_TextBox_IV(this.TextBox_Key.Text);

            if (Utils.DenyExtensionInOut(LibPaths.OutAppPath + strFileName))
            {
                SpanLeftFile.Visible = true;
                imgIn.Src = "../res/img/crypt/file_warning.gif";
                SpanLabel.Visible = true;
                uploadResult.Visible = true;
                uploadResult.Text = "File extension \"" + System.IO.Path.GetExtension(strFilePath) +
                    "\" denied for upload!";                

                ((EncodeMaster)(this.Master)).SetInfoMsg(uploadResult.Text, Severity.Warn);
                ((Area23)((this.Master).Master)).SetInfoMsg(uploadResult.Text, Severity.Warn);

                SetBackgroundPicture("../res/img/crypt/AesBGTextWithPipe.gif", Color.DarkOrange);

                try
                {
                    if (System.IO.File.Exists(strFilePath))
                        System.IO.File.Delete(strFilePath);
                }
                catch (Exception exFile)
                {
                    Area23Log.LogOriginMsgEx("CoolCrypt.aspx", "EnDeCryptUploadFile", exFile);
                    try
                    {
                        System.IO.File.Move(strFilePath, strFilePath.Replace("/out/", "/tmp/") + DateTime.Now.Ticks);
                    }
                    catch { }
                }

                return;
            }
            ResetVisibleDivs();

            string savedTransFile = "", outMsg = "";
            byte[] inBytes = new byte[65536];
            // int strLen = 0;

            if (!Enum.TryParse<CipherMode2>(this.DropDownList_CipherMode.SelectedValue, out cmode2))
                cmode2 = DefaultCipherMode2;

            // CFile cFile;
            if (!string.IsNullOrEmpty(strFileName) &&
                ((pfile != null && (pfile.ContentLength > 0 || pfile.FileName.Length > 0)) ||
                (!string.IsNullOrEmpty(fileSavedName) && System.IO.File.Exists(fileSavedName))))
            {
                if (!string.IsNullOrEmpty(fileSavedName) && System.IO.File.Exists(fileSavedName))
                    inBytes = System.IO.File.ReadAllBytes(fileSavedName);
                else if (pfile != null && (pfile.ContentLength > 0 || pfile.FileName.Length > 0))
                    inBytes = pfile.InputStream.ToByteArray();

                // cFile = new CFile(inBytes, strFileName);
                cipherPipe = new CipherPipe(pipeAlgortihms);
                cipherPipe.CMode2 = cmode2;

                // write source file hash
                this.TextBoxSource.Text =
                    "File: " + strFileName + "\n" +
                    "StreamLength: " + inBytes.Length + "\n" +
                    "MD5Sum " + MD5Sum.Hash(inBytes, strFileName) + "\n" +
                    "Sha256 " + Sha256Sum.Hash(inBytes, strFileName) + "\n";
                uploadResult.Text = "";

                byte[] outBytes = new byte[inBytes.Length];
                imgOut.Src = LibPaths.ResAppPath + "img/crypt/file_warning.gif";

                if (crypt)
                {
                    strFileName += zipType.ZipFileExtension(cipherPipe.PipeString);
                    // cFile.EncryptToJson(key, hash, encType, zipType, keyHash);
                    // cipherPipe.EncrpytFileBytesGoRounds(inBytes, key, hash, encType, zipType, keyHash);
                    outBytes = cipherPipe.EncryptEncodeBytes(inBytes, key, hash,
                        (CheckBox_Encode.Checked) ? encType : EncodingType.None,
                        zipType, keyHash, cmode2);

                    if (CheckBox_Encode.Checked)
                    {
                        strFileName += "." + encType.ToString().ToLowerInvariant();                        
                    }                    
                    savedTransFile = this.ByteArrayToFile(outBytes, out outMsg, strFileName, LibPaths.SystemDirOutPath);

                    imgOut.Src = LibPaths.ResAppPath + "img/crypt/encrypted.png";

                    if (!string.IsNullOrEmpty(savedTransFile) && !string.IsNullOrEmpty(outMsg))
                        uploadResult.Text = string.Format("{0}x crypt {1}", cipherPipe.PipeString.Length, outMsg);
                    else
                        uploadResult.Text = "file failed to encrypt and save!";
                }
                else // decrypt
                {
                    string decryptedText = string.Empty;
                    strFileName = strFileName.EndsWith(".hex") ? strFileName.Replace(".hex", "") : strFileName;
                    strFileName = strFileName.EndsWith(".oct") ? strFileName.Replace(".oct", "") : strFileName;

                    string ext = strFileName.GetExtensionFromFileString();
                    EncodingType extEncType = EncodingTypesExtensions.GetEncodingTypeFromFileExt(ext);
                    if (extEncType != EncodingType.None && extEncType != EncodingType.Null)
                    {
                        string error = "";
                        string cipherText = System.Text.Encoding.UTF8.GetString(inBytes);
                        if (!extEncType.GetEnCoder().IsValidShowError(cipherText, out error))
                        {
                            uploadResult.Text = "file isn't a valid " + extEncType.ToString() + " encoding. Invalid characters: " + error;
                            SpanLabel.Visible = true;
                            return;
                        }
                        // inBytes = extEncType.GetEnCoder().DeCode(cipherText);

                        // strFileName = strFileName.EndsWith("." + extEncType.GetEncodingFileExtension()) ? strFileName.Replace("." + extEncType.GetEncodingFileExtension(), "") : strFileName;
                    }

                    outBytes = cipherPipe.DecodeDecrpytBytes(inBytes,
                        key, hash, extEncType, zipType, keyHash, cmode2);
                    
                    strFileName = strFileName.StripCiphersInFileName();

                    imgOut.Src = LibPaths.ResAppPath + "img/crypt/decrypted.png";
                    savedTransFile = ByteArrayToFile(outBytes, out outMsg, strFileName, LibPaths.SystemDirOutPath);
                    uploadResult.Text = string.Format("decrypt to {0}", outMsg);
                }

                // set a href to saved trans file
                aTransFormed.HRef = LibPaths.OutAppPath + savedTransFile;

                // write destination file hash
                this.TextBoxDestionation.Text =
                    "File: " + savedTransFile + "\n" +
                    "StreamLength: " + outBytes.Length + "\n" +
                    "MD5Sum " + MD5Sum.Hash(LibPaths.SystemDirOutPath + savedTransFile) + "\n" +
                    "Sha256 " + Sha256Sum.Hash(LibPaths.SystemDirOutPath + savedTransFile) + "\n";

                ((EncodeMaster)(this.Master)).SetInfoMsg(uploadResult.Text, Severity.Info);
                ((Area23)((this.Master).Master)).SetInfoMsg(uploadResult.Text, Severity.Info);

                // Display the result of the upload.
                ClearPostedFileSession(true);

                SetBackgroundPicture("../res/img/crypt/AesBGFile.gif", Color.DarkOrange);
            }
            else
            {
                uploadResult.Text = "Click 'Browse' to select the file to upload.";
                ClearPostedFileSession(false);
                SpanLabel.Visible = true;

                SetBackgroundPicture("../res/img/crypt/AesImproveBG.gif", Color.BlueViolet);
            }

        }


        #endregion file_handling_members 

        #region helper methods

        /// <summary>
        /// SetBackgroundPicture sets background picture of <see cref="DivCryptImprove"/>
        /// </summary>
        /// <param name="bgPicBackUrl">url to background picture</param>
        /// <param name="encryptTextBoxColor"><see cref="Color.Black">Color.Black</see> for reset, otherwise color to set border</param>
        protected void SetBackgroundPicture(string bgPicBackUrl, Color encryptTextBoxColor)
        {
            //if (!bgPictureUrl.Contains(LibPaths.AppUrlPath) && bgPictureUrl.StartsWith("../res/"))
            //    bgPictureUrl = bgPictureUrl.Replace("../res/", LibPaths.AppUrlPath + "/res/");
            DivCryptImprove.Attributes["style"] = $"padding-left: 40px; margin-left: 2px; background-image: url('{bgPicBackUrl}'); background-repeat: no-repeat; background-color: transparent;";
            DivCryptImprove.Style["background-image"] = $"url('{bgPicBackUrl}')";
            
            this.TextBox_Encryption.BorderColor = encryptTextBoxColor;
            if (encryptTextBoxColor == Color.Black)
            {
                this.TextBox_Encryption.BorderStyle = BorderStyle.Solid;
                this.TextBox_Encryption.BorderWidth = 1;
            }
            else
            {
                this.TextBox_Encryption.BorderStyle = BorderStyle.Double;                
                this.TextBox_Encryption.BorderWidth = 2;
            }
        }

        /// <summary>
        /// SetCipherPipeOnChangeControl upfates  <see cref="cipherPipe"/> based on text in  <see cref="TextBox_Encryption.Text"/>
        /// draws PipeImage wirh <see  cref="SetCipherPipeImage(CipherPipe, bool)"´/>
        /// </summary>
        /// <param name="sender">object sender</param>
        /// <param name="e">EventArgs e</param>
        protected void SetCipherPipeOnChangeControl(object sender, EventArgs e)
        {
            if (!string.IsNullOrEmpty(this.TextBox_Encryption.Text) && !string.IsNullOrEmpty(this.TextBox_Key.Text))
            {
                pipeAlgortihms = CipherEnumExtensions.ParsePipeText(this.TextBox_Encryption.Text);
                if (pipeAlgortihms != null && pipeAlgortihms.Length > 0)
                {
                    Reset_TextBox_IV(this.TextBox_Key.Text);
                    cipherPipe = new CipherPipe(pipeAlgortihms, 8, encType, zipType, keyHash, cmode2);
                    SetCipherPipeImage(cipherPipe, false);
                    SetBackgroundPicture("../res/img/crypt/AesImproveBGWithPipe.gif", Color.Coral);

                    ((EncodeMaster)(this.Master)).SetInfoMsg($"CipherPipe length {pipeAlgortihms.Length} set.", Severity.Info);
                    ((Area23)((this.Master).Master)).SetInfoMsg($"CipherPipe length {cipherPipe.InPipe.Length} set.", Severity.Info);
                }
            }
        }

        /// <summary>
        /// Resets TextBox Key_IV to standard value for <see cref="Constants.AUTHOR_EMAIL"/>
        /// </summary>
        /// <param name="userEmailKey">user email key to generate key bytes iv</param>
        protected void Reset_TextBox_IV(string userEmailKey = "")
        {
            if (!string.IsNullOrEmpty(userEmailKey))
                this.TextBox_Key.Text = userEmailKey;
            else if (string.IsNullOrEmpty(this.TextBox_Key.Text))
                this.TextBox_Key.Text = Constants.AUTHOR_EMAIL;
            Session[Constants.AES_ENVIROMENT_KEY] = this.TextBox_Key.Text;

            if (!Enum.TryParse<KeyHash>(RadioButtonList_Hash.SelectedKeyHashValue, out keyHash))
                keyHash = KeyHash.Hex;
            zipType = ZipTypeExtensions.GetZipType(DropDownList_Zip.SelectedValue);
            if (!Enum.TryParse<EncodingType>(DropDownList_Encoding.SelectedValue, out encType))
                encType = EncodingType.Base64;
            if (!Enum.TryParse<CipherMode2>(this.DropDownList_CipherMode.SelectedValue, out cmode2))
                cmode2 = DefaultCipherMode2;

            key = this.TextBox_Key.Text;
            hash = keyHash.Hash(TextBox_Key.Text);
            TextBox_IV.Text = hash;
            pipeAlgortihms = CipherEnumExtensions.ParsePipeText(this.TextBox_Encryption.Text);
            uploadResult.Text = ""; 

            this.TextBox_IV.ForeColor = this.TextBox_Key.ForeColor;
            this.TextBox_IV.BorderColor = Color.LightGray;
            this.TextBox_IV.BorderStyle = BorderStyle.Solid;
            this.TextBox_IV.BorderWidth = 1;

            this.TextBoxSource.ForeColor = this.TextBox_Key.ForeColor;
            this.TextBoxSource.BorderStyle = BorderStyle.Solid;
            this.TextBoxSource.BorderColor = Color.LightGray;
            this.TextBoxSource.BorderWidth = 1;

            this.TextBoxDestionation.ForeColor = this.TextBox_Key.ForeColor;
            this.TextBoxDestionation.BorderStyle = BorderStyle.Solid;
            this.TextBoxDestionation.BorderColor = Color.LightGray;
            this.TextBoxDestionation.BorderWidth = 1;

            this.TextBox_Encryption.BorderStyle = BorderStyle.Solid;
            this.TextBox_Encryption.BorderColor = Color.LightGray;
            this.TextBox_Encryption.BorderWidth = 1;

            // this.LiteralWarn.Text = "Hint: 7zip compression is still noty implemented, please use only gzip, bzip2 and zip.";            

            if ((Session[Constants.UPSAVED_FILE] != null) && System.IO.File.Exists((string)Session[Constants.UPSAVED_FILE]))
            {
                SpanLabel.Visible = true;
                SpanLeftFile.Visible = true;
            }
            else
            {
                ClearPostedFileSession(false);
            }
            SpanRightFile.Visible = false;

            SetBackgroundPicture("../res/img/crypt/AesImproveBG.gif", Color.Black);

        }

        /// <summary>
        /// removes posted file from session and file location
        /// </summary>
        protected void ClearPostedFileSession(bool spansVisible = false)
        {
            if ((Session[Constants.UPSAVED_FILE] != null))
            {
                if (System.IO.File.Exists((string)Session[Constants.UPSAVED_FILE]))
                {
                    try
                    {
                        System.IO.File.Delete((string)Session[Constants.UPSAVED_FILE]);
                        Session.Remove(Constants.UPSAVED_FILE);
                    }
                    catch (Exception exi)
                    {
                        Area23Log.LogStatic(exi);
                    }
                }

            }
            imgIn.Alt = "";
            aUploaded.HRef = "#";

            SpanRightFile.Visible = spansVisible;
            SpanLeftFile.Visible = spansVisible;
            SpanLabel.Visible = spansVisible;
        }

        protected void ResetVisibleDivs()
        {
            divHint.Visible = true;
            divFileResult.Visible = true;
            divPipeImage.Visible = false;
        }

        protected void SetCipherPipeImage(CipherPipe pipe, bool inverse = false)
        {
            divHint.Visible = false;
            divPipeImage.Visible = true;
            divFileResult.Visible = false;
            Bitmap encBmp = (inverse) ? (new Bitmap(pipe.GenerateDecryptPipeImage())) : new Bitmap(pipe.GenerateEncryptPipeImage());
            MemoryStream ms = new MemoryStream();
            encBmp.Save(ms, ImageFormat.Gif);
            var base64Data = Convert.ToBase64String(ms.ToArray());
            this.imgPipe.Src = "data:image/gif;base64," + base64Data;
        }

        #endregion helper methods

    }

}