using Area23.At.Framework.Library.Crypt.Cipher.Aead;
using Area23.At.Framework.Library.Crypt.Cipher.Wrap;
using Area23.At.Framework.Library.Crypt.Hash;
using Area23.At.Framework.Library.Static;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Engines;
using Org.BouncyCastle.Crypto.Parameters;
using System;
using System.Text;
using System.Windows.Controls;
using System.Windows.Input;

namespace Area23.At.Framework.Library.Crypt.Cipher
{

    /// <summary>
    /// CryptParams parameters for encryption algorithm engine
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <listheader>code changes</listheader>
    /// <item>
    /// 2026-02-11 alert-fix-13 changed mode from "ECB" to "CFB"     
    /// Reason: Git security scans
    /// consequences: no more fully deterministic math bijective proper symmertric cipher en-/decryption in pipe
    /// fixed attacks: not so easy REPLY attacks with binary format header and heuristic key collection
    /// </item>
    /// <item>
    /// 2026-mm-dd [enter pull request name here] [enter what you did here]
    /// Reason: [enter a senseful reason]
    /// consequences: [describe most impactful consequences of bugfix or code change request]
    /// fixed [vulnerability, code smell]: [Describe understandable precise in 1-2 setences]
    /// </item>
    /// </list>
    /// </remarks>
    public class CryptParams
    {

        #region Properties

        public CipherEnum Cipher { get; set; }

        public AeadCipherEnum AeadCipher { get; set; }

        public WrapCipherEnum WrapCipher { get; set; }

        public string Key { get; set; }

        public string Hash { get; set; }

        public byte[] keyed = new byte[32];
        public byte[] hashed = new byte[32];


        public string Mode { get => CMode2.ToString(); set => CMode2 = CipherModeExtensions.ParseText(value); }

        public System.Security.Cryptography.CipherMode CMode
        {
            get => CMode2.ToCipherMode();
            set => CMode2 = value.FromCipherMode();
        }

        public CipherMode2 CMode2 { get; internal set; }

        public int Size { get; internal set; }

        public int KeyLen { get; internal set; }

        public int IvLen { get; internal set; }

        public ICipherParameters CipherParameters { get; internal set; }

        public KeyHash KeyHashing { get; set; }

        #endregion Properties

        #region Constructors

        /// <summary>
        /// standard ctor with <see cref="CipherEnum.Aes"/> default
        /// </summary>
        public CryptParams()
        {
            Cipher = CipherEnum.Aes;
            AeadCipher = AeadCipherEnum.AesCcm;
            WrapCipher = WrapCipherEnum.AesWrapPad;
            Size = 256;
            KeyLen = 32;
            IvLen = 32;
            CMode2 = CipherMode2.ECB;
            KeyHashing = KeyHash.Hex;
        }



        /// <summary>
        /// CryptParams constructor with <see cref="CipherEnum">CipherEnum</see>
        /// </summary>
        /// <param name="blockCipherAlgo">symmetric block cipher algo <see cref="CipherEnum"/></param>
        /// <param name="key"> user key for encryption</param>
        /// <param name="hash">hashed user key</param>
        /// <param name="keyHash"><see cref="KeyHash"/></param>
        /// <param name="cmode"><see cref="CipherMode2"/></param>
        public CryptParams(CipherEnum blockCipherAlgo, string key, string hash, KeyHash keyHash, CipherMode2 cmode = CipherMode2.ECB) :
            this()
        {
            Cipher = blockCipherAlgo;
            Key = key;
            KeyHashing = keyHash;
            Hash = (string.IsNullOrEmpty(hash)) ? keyHash.Hash(key) : hash;
            keyed = Encoding.UTF8.GetBytes(Key);
            hashed = Encoding.UTF8.GetBytes(Hash);
            CMode2 = cmode;

            CipherParameters = SetCipherParameters(false);
        }

        /// <summary>
        /// CryptParams constructor with <see cref="AeadCipherEnum">AeadCipherEnum</see>
        /// </summary>
        /// <param name="aeadCipherAlgo">symmetric block cipher algo <see cref="AeadCipherEnum"/></param>
        /// <param name="key"> user key for encryption</param>
        /// <param name="hash">hashed user key</param>
        /// <param name="keyHash"><see cref="KeyHash"/></param>
        /// <param name="cmode"><see cref="CipherMode2"/></param>
        public CryptParams(AeadCipherEnum aeadCipherAlgo, string key, string hash, KeyHash keyHash, CipherMode2 cmode = CipherMode2.ECB) :
            this()
        {
            AeadCipher = aeadCipherAlgo;
            Key = key;
            KeyHashing = keyHash;
            Hash = (string.IsNullOrEmpty(hash)) ? keyHash.Hash(key) : hash;
            keyed = Encoding.UTF8.GetBytes(Key);
            hashed = Encoding.UTF8.GetBytes(Hash);
            CMode2 = cmode;

            CipherParameters = SetCipherParameters(false);
        }

        /// <summary>
        /// CryptParams constructor with <see cref="WrapCipherEnum">AeadCipherEnum</see>
        /// </summary>
        /// <param name="wrapCipherAlgo">symmetric block cipher algo <see cref="WrapCipherEnum"/></param>
        /// <param name="key"> user key for encryption</param>
        /// <param name="hash">hashed user key</param>
        /// <param name="keyHash"><see cref="KeyHash"/></param>
        /// <param name="cmode"><see cref="CipherMode2"/></param>
        public CryptParams(WrapCipherEnum wrapCipherAlgo, string key, string hash, KeyHash keyHash, CipherMode2 cmode = CipherMode2.ECB) :
         this()
        {
            WrapCipher = wrapCipherAlgo;
            Key = key;
            KeyHashing = keyHash;
            Hash = (string.IsNullOrEmpty(hash)) ? keyHash.Hash(key) : hash;
            keyed = Encoding.UTF8.GetBytes(Key);
            hashed = Encoding.UTF8.GetBytes(Hash);
            CMode2 = cmode;

            CipherParameters = SetCipherParameters(false);
        }


        public CryptParams(CipherEnum cipherAlgo, string key, KeyHash keyHash, CipherMode2 cmode = CipherMode2.ECB) :
            this(cipherAlgo, key, keyHash.Hash(key), keyHash, cmode)
        { }

        /// <summary>
        /// constructs a <see cref="CryptParams"/> object by <see cref="CipherEnum"/>
        /// with additional <see cref="Key"/> and <see cref="Hash"/>
        /// </summary>
        /// <param name="cipherAlgo"><see cref="CipherEnum"/></param>
        /// <param name="key">secret key</param>
        /// <param name="hash">corresponding key hash</param>
        public CryptParams(CipherEnum cipherAlgo, string key, string hash) :
            this(cipherAlgo, key, hash, KeyHash.Hex)
        { }


        /// <summary>
        /// Constructs instance via another object instance
        /// </summary>
        /// <param name="cryptParams">another instance</param>
        public CryptParams(CryptParams cryptParams) : this()
        {
            this.Cipher = cryptParams.Cipher;
            this.AeadCipher = cryptParams.AeadCipher;
            this.WrapCipher = cryptParams.WrapCipher;
            this.Key = (cryptParams.Key == null || cryptParams.Key.Length == 0) ?
                    Constants.AUTHOR_EMAIL : cryptParams.Key;
            KeyHashing = cryptParams.KeyHashing;
            Hash = (string.IsNullOrEmpty(cryptParams.Hash)) ? KeyHashing.Hash(Key) : cryptParams.Hash;
            keyed = Encoding.UTF8.GetBytes(Key);
            hashed = Encoding.UTF8.GetBytes(Hash);
            CMode2 = cryptParams.CMode2;

            CipherParameters = SetCipherParameters(false);
        }

        #endregion Constructors

        #region helper members


        public ICipherParameters SetCipherParameters(bool keyOnly = false)
        {
            KeyParameter keyParam = new KeyParameter(keyed);

            if (keyOnly)
                CipherParameters = keyParam;
            else
                CipherParameters = new ParametersWithIV(keyParam, hashed);

            return CipherParameters;
        }

        public ICipherParameters SetBlockSizeKeyIvLen(int blockSize = 128, int keyLen = 16, int ivLen = 16, bool keyOnly = false)
        {
            Size = (blockSize < 1) ? 256 : blockSize;
            KeyLen = (keyLen < 1) ? 32 : keyLen;
            IvLen = (ivLen < 1) ? 32 : ivLen;
            if (KeyLen > 0)
                keyed = keyed.StretchCutToLength(KeyLen);
            if (IvLen > 0)
                hashed = hashed.StretchCutToLength(IvLen);

            return SetCipherParameters(keyOnly);
        }

        public ICipherParameters SetKeyIvLen(int keyLen = 32, int ivLen = 32, bool keyOnly = false)
            => SetBlockSizeKeyIvLen(256, keyLen, ivLen, keyOnly);

        #endregion helper members


    }

}
