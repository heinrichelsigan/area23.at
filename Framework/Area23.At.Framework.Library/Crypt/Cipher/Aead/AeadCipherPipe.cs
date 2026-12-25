using Area23.At.Framework.Library.Cqr;
using Area23.At.Framework.Library.Crypt.Cipher.Block;
using Area23.At.Framework.Library.Crypt.Cipher.Stream;
using Area23.At.Framework.Library.Crypt.Cipher.Symmetric;
using Area23.At.Framework.Library.Crypt.EnDeCoding;
using Area23.At.Framework.Library.Crypt.Hash;
using Area23.At.Framework.Library.Static;
using Area23.At.Framework.Library.Util;
using Area23.At.Framework.Library.Zfx;
using Newtonsoft.Json;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Engines;
using Org.BouncyCastle.Crypto.Modes;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Utilities;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Documents;

namespace Area23.At.Framework.Library.Crypt.Cipher.Aead
{

    /// <summary>
    /// Provides a simple crypt pipe for <see cref="AeadCipherEnum"/>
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
    public class AeadCipherPipe : CipherPipe
    {

        #region fields and properties
        protected internal new AeadCipherEnum[] inPipe;
        protected internal bool includeWraoCiphers = false;
        // private readonly string pipeString;


        /// <summary>
        /// InPipe is current encryption pipe
        /// </summary>
        public new AeadCipherEnum[] InPipe { get => inPipe; set => inPipe = value; }

        /// <summary>
        /// OutPipe will always be generated from <see cref="InPipe"/>
        /// </summary>
        public new AeadCipherEnum[] OutPipe { get => inPipe.ToList().Reverse<AeadCipherEnum>().ToArray(); }

        public virtual bool IncludeWrapCiphers { get => includeWraoCiphers; }

        /// <summary>
        /// PipeString will always be generated on the fly from <see cref="InPipe"/>
        /// </summary>
        public override string PipeString
        {
            get
            {
                string pipeString = "";
                foreach (AeadCipherEnum cipher in inPipe)
                    pipeString += cipher.GetCipherChar();
                return pipeString;
            }
        }



        public override string CipherBytesString
        {
            get
            {
                string byteString = "";
                int ii = 0;
                foreach (byte b in PipeCipherBytes)
                {
                    byteString += ((++ii) > 1) ? ":" : "";
                    byteString += String.Format("{0:x2}", b);
                }

                return byteString;
            }
        }

        public override byte[] PipeCipherBytes
        {
            get
            {
                byte[] hexBytes = new byte[8];
                for (int wc = 0; wc < InPipe.Length; wc++)
                {
                    hexBytes[wc] = (byte)(InPipe[wc]);
                }
                return hexBytes.FillWithZeros(8);
            }
        }

#if STAGE_DICT_PIPE_DBG
            public new Dictionary<AeadCipherEnum, byte[]> stageDictionary = new Dictionary<AeadCipherEnum, byte[]>();

            public new string HexStages
            {
                get
                {
                    string hexOut = string.Empty;
                    foreach (var stage in stageDictionary)
                    {
                        hexOut += stage.Key.ToString() + "\r\n" + Hex16.ToHex16(stage.Value) + "\r\n";
                    }

                    return hexOut;
                }
            }
#endif

        #endregion fields and properties

        #region ctor AeadCipherPipe

        /// <summary>
        /// parameterless default constructor for <see cref="AeadCipherPipe"/>
        /// </summary>
        public AeadCipherPipe()
        {
            cipherKey = ""; //
            cipherHash = "";
            inPipe = (new List<AeadCipherEnum>()).ToArray();
            encodeType = EncodingType.Base64;
            zType = ZipType.None;
            kHash = KeyHash.Empty;
            CMode2 = CipherMode2.ECB;
        }


        /// <summary>
        /// CipherPipe constructor with an array of <see cref="T:AeadCipherEnum[]"/> as inpipe
        /// </summary>
        /// <param name="aeadCipherEnums">array of <see cref="T:AeadCipherEnum[]"/> as inpipe</param>
        /// <param name="maxpipe">size of max. pipe stages, can't be greater than <see cref="Constants.PIPE_MAX_LEN"/></param>
        /// <param name="encType"><see cref="EncodeType"/></param>
        /// <param name="zpType"><see cref="ZipType"/></param>
        /// <param name="kh"><see cref="KeyHash"/></param>
        /// <param name="cmode2"><see cref="CipherMode2"/></param>
        public AeadCipherPipe(AeadCipherEnum[] aeadCipherEnums, uint maxpipe = Constants.PIPE_MAX_LEN,
            EncodingType encType = EncodingType.Base64, ZipType zpType = ZipType.None, KeyHash kh = KeyHash.Hex,
            CipherMode2 cmode2 = CipherMode2.ECB)
        {
            // What ever is entered here as parameter, maxpipe has to be not greater Constants.PIPE_MAX_LEN, because of no such agency
            maxpipe = (maxpipe > Constants.PIPE_MAX_LEN) ? Constants.PIPE_MAX_LEN : maxpipe; // if somebody wants more, he/she/it gets less

            int isize = Math.Min(((int)aeadCipherEnums.Length), ((int)maxpipe));
            inPipe = new AeadCipherEnum[isize];
            Array.Copy(aeadCipherEnums, inPipe, isize);

            encodeType = encType;
            zType = zpType;
            kHash = kh;
            CMode2 = cmode2;
        }

        /// <summary>
        /// CipherPipe constructor with an array of <see cref="T:string[]"/> cipherAlgos as inpipe
        /// </summary>
        /// <param name="cipherAlgos">array of <see cref="T:string[]"/> as inpipe</param>
        /// <param name="maxpipe">maximum lentgh <see cref="Constants.PIPE_MAX_LEN"/></param>
        /// <param name="encType"><see cref="EncodeType"/></param>
        /// <param name="zpType"><see cref="Zip.ZipType"/></param>
        /// <param name="kh"><see cref="KeyHash"/></param>
        /// <param name="cmode2"><see cref="CipherMode2"/></param>
        public AeadCipherPipe(string[] cipherAlgos, uint maxpipe = Constants.PIPE_MAX_LEN, EncodingType encType = EncodingType.Base64,
            ZipType zpType = ZipType.None, KeyHash kh = KeyHash.Hex,
            CipherMode2 cmode2 = CipherMode2.ECB)
        {
            // What ever is entered here as parameter, maxpipe has to be not greater Constants.PIPE_MAX_LEN, because of no such agency
            maxpipe = (maxpipe > Constants.PIPE_MAX_LEN) ? Constants.PIPE_MAX_LEN : maxpipe; // if somebody wants more, he/she/it gets less

            List<AeadCipherEnum> aeadCipherEnums = new List<AeadCipherEnum>();
            int cnt = 0;
            foreach (string algo in cipherAlgos)
            {
                if (!string.IsNullOrEmpty(algo))
                {
                    AeadCipherEnum cipherAlgo = AeadCipherEnum.AesCcm;
                    if (!Enum.TryParse<AeadCipherEnum>(algo, out cipherAlgo))
                        cipherAlgo = AeadCipherEnum.AesCcm;

                    aeadCipherEnums.Add(cipherAlgo);

                    if (++cnt > maxpipe)
                        break;
                }
            }

            inPipe = aeadCipherEnums.ToArray();

            encodeType = encType;
            kHash = kh;
            zType = zpType;
            CMode2 = cmode2;
        }

        /// <summary>
        /// AeadCipherPipe ctor with array of user key bytes
        /// </summary>
        /// <param name="keyBytes">user key bytes</param>
        /// <param name="maxpipe">maximum lentgh <see cref="Constants.PIPE_MAX_LEN"/></param>
        /// <param name="encType"><see cref="EncodeType"/></param>
        /// <param name="zpType"><see cref="Zip.ZipType"/></param>
        /// <param name="kh"><see cref="KeyHash"/></param>
        /// <param name="cmode2"><see cref="CipherMode2"/></param>
        /// <param name="wrapCiphers"></param>
        /// <exception cref="ArgumentException"></exception>
        public AeadCipherPipe(byte[] keyBytes, uint maxpipe = Constants.PIPE_MAX_LEN,
            EncodingType encType = EncodingType.Base64, ZipType zpType = ZipType.None, KeyHash kh = KeyHash.Hex,
            CipherMode2 cmode2 = CipherMode2.ECB, bool wrapCiphers = false)
        {
            includeWraoCiphers = wrapCiphers;
            int moduloMax = AeadCipherEnumExtensions.GetCipherTypes().Length;
            // What ever is entered here as parameter, maxpipe has to be not greater Constants.PIPE_MAX_LEN, because of no such agency
            maxpipe = (maxpipe > Constants.PIPE_MAX_LEN) ? Constants.PIPE_MAX_LEN : maxpipe; // if somebody wants more, he/she/it gets less


            List<AeadCipherEnum> pipeList = new List<AeadCipherEnum>();
            HashSet<byte> hashBytes = new HashSet<byte>();

            for (int i = 0; i < keyBytes.Length && pipeList.Count < maxpipe; i++)
            {
                byte cb = (byte)((int)((int)keyBytes[i] % moduloMax));
                // mit magic add to generate deterministic more on same bytes
                if (hashBytes.Contains(cb))
                    cb = (byte)((int)(cb + Math.Pow(2, i) + keyBytes.Length) % moduloMax);
                if (hashBytes.Contains(cb))
                    cb = (byte)((int)(cb + Math.Pow(3, i) + keyBytes.Length) % moduloMax);
                hashBytes.Add(cb);

                AeadCipherEnum cipherEnm = AeadCipherEnumExtensions.ByteCipherDict[cb];
                pipeList.Add(cipherEnm);

                Area23Log.LogOriginMsg("AeadCipherPipe",
                        "keybyts[" + i + "]=" + keyBytes[i] + " byte cb = " + (int)cb + " AeadCipherEnum: " + cipherEnm, 2);
                if (!Constants.NOLog)
                    Console.Out.WriteLine("keybyts[" + i + "]=" + keyBytes[i] + " byte cb = " + (int)cb + " AeadCipherEnum: " + cipherEnm);
            }

            inPipe = pipeList.ToArray();

            zType = zpType;
            encodeType = encType;
            kHash = kh;
            CMode2 = cmode2;

        }

        /// <summary>
        /// Constructs a <see cref="AeadCipherPipe"/> from key and hash
        /// by getting <see cref="T:byte[]">byte[] keybytes</see> with <see cref="CryptHelper.GetUserKeyBytes(string, string, int)"/>
        /// </summary>
        /// <param name="key">secret key to generate pipe</param>
        /// <param name="hash">hash value of secret key</param>
        /// <param name="encType"></param>
        /// <param name="zpType"></param>
        /// <param name="kh"></param>
        /// <param name="cmode2"><see cref="CipherMode2"/></param>
        /// <param name="streamCiphers"></param>
        public AeadCipherPipe(string key, string hash, EncodingType encType = EncodingType.Base64,
            ZipType zpType = ZipType.None, KeyHash kh = KeyHash.Hex,
            CipherMode2 cmode2 = CipherMode2.ECB, bool streamCiphers = false)
            : this(CryptHelper.GetKeyBytesSimple(key, hash, Constants.PIPE_KEY_HASH_LEN), Constants.PIPE_MAX_LEN, encType, zpType, kh, cmode2, streamCiphers)
        {
            cipherKey = key;
            cipherHash = hash;
        }

        /// <summary>
        /// AeadCipherPipe ctor with only key
        /// </summary>
        /// <param name="key"></param>
        /// <param name="streamCiphers"></param>
        public AeadCipherPipe(string key, bool streamCiphers = false)
            : this(key, EnDeCodeHelper.KeyToHex(key), EncodingType.Base64, ZipType.None, KeyHash.Hex,
                  CipherMode2.ECB, streamCiphers)
        {
            cipherKey = key;
        }

        #endregion ctor CipherPipe


        #region json

        /// <summary>
        /// ToJson 
        /// </summary>
        /// <returns>serialized string</returns>
        public override string ToJson() => JsonConvert.SerializeObject(this, Formatting.Indented);

        /// <summary>
        /// FromJson
        /// </summary>
        /// <param name="json">serialized json</param>
        /// <returns><see cref="CipherPipe"/></returns>
        public new AeadCipherPipe FromJson(string json)
        {
            AeadCipherPipe pipe = JsonConvert.DeserializeObject<AeadCipherPipe>(json);
            if (pipe == null)
            {
                this.inPipe = pipe.InPipe;
                this.encodeType = pipe.EncodeType;
                this.kHash = pipe.KHash;
                this.zType = pipe.ZType;
                this.cipherKey = pipe.cipherKey;
                this.cipherHash = pipe.cipherHash;
                this.CMode2 = pipe.CMode2;
            }
            return pipe;
        }

        #endregion json


        #region static members EncryptBytesFast DecryptBytesFast


        /// <summary>
        /// Generic encrypt bytes to bytes
        /// </summary>
        /// <param name="inBytes">Array of byte</param>
        /// <param name="aeadCipherAlgo"><see cref="AeadCipherEnum"/> both symmetric and asymetric cipher algorithms</param>
        /// <param name="secretKey">secret key to decrypt</param>
        /// <param name="hash">key's hash</param>
        /// <param name="cmode2"></param>
        /// <returns>encrypted byte Array</returns>
        /// <exception cref="ArgumentNullException"></exception>
        public static new byte[] EncryptBytesFast(byte[] inBytes, AeadCipherEnum aeadCipherAlgo,
            string secretKey, string hash, KeyHash keyHash, CipherMode2 cmode2 = CipherMode2.ECB)
        {
            if (string.IsNullOrEmpty(secretKey))
                throw new ArgumentNullException("seretkey");
            if (string.IsNullOrEmpty(hash))
                // throw new ArgumentNullException("hash");
                hash = "";

            CryptParams cpParams = new CryptParams(aeadCipherAlgo, secretKey, hash, keyHash, cmode2);
            Area23Log.LogOriginMsg("CipherPipe", $"Encrypt algo is {aeadCipherAlgo} ", 2);
            byte[] encryptBytes = inBytes;

            switch (aeadCipherAlgo)
            {
                case AeadCipherEnum.AesCcm:
                case AeadCipherEnum.AesGcm:
                case AeadCipherEnum.Ascon:
                case AeadCipherEnum.AsconAead128:
                case AeadCipherEnum.ChachaPoly:
                default:
                    encryptBytes = new AeadCipher(cpParams, true).Encrypt(inBytes);
                    break;
            }

            return encryptBytes;
        }

        /// <summary>
        /// Generic decrypt bytes to bytes
        /// </summary>
        /// <param name="cipherBytes">Encrypted array of byte</param>
        /// <param name="aeadCipherAlgo"><see cref="AeadCipherEnum"/>both symmetric and asymetric cipher algorithms</param>
        /// <param name="secretKey">secret key to decrypt</param>
        /// <param name="hash">key's hash</param>
        /// <returns>decrypted byte Array</returns>
        public static new byte[] DecryptBytesFast(byte[] cipherBytes, AeadCipherEnum aeadCipherAlgo,
            string secretKey, string hash, KeyHash keyHash,
            CipherMode2 cmode2 = CipherMode2.ECB)
        {
            if (string.IsNullOrEmpty(secretKey))
                throw new ArgumentNullException("seretkey");
            if (string.IsNullOrEmpty(hash))
                hash = "";
            // bool sameKey = true;
            CryptParams cpParams = new CryptParams(aeadCipherAlgo, secretKey, hash, keyHash, cmode2);
            byte[] decryptBytes = cipherBytes;
            Area23Log.LogOriginMsg("CipherPipe", $"Decrypt algo is {aeadCipherAlgo} ", 2);

            switch (aeadCipherAlgo)
            {
                case AeadCipherEnum.AesCcm:
                case AeadCipherEnum.AesGcm:
                case AeadCipherEnum.Ascon:
                case AeadCipherEnum.AsconAead128:
                case AeadCipherEnum.ChachaPoly:
                default:
                    decryptBytes = new AeadCipher(cpParams, false).Decrypt(cipherBytes);
                    break;
            }


            return decryptBytes; // EnDeCodeHelper.GetBytesTrimNulls(decryptBytes);
        }



        /// <summary>
        /// EncrpytT
        /// </summary>
        /// <typeparam name="TRet">
        ///     <see cref="T:string"/>
        ///     <see cref="T:char[]"/>  <see cref="T:IEnumerable{char}"/>
        ///     <see cref="T:bytes[]"/> <see cref="T:IEnumerable{byte}"/>
        /// </typeparam>
        /// <typeparam name="TIn">
        ///     <see cref="T:string"/>
        ///     <see cref="T:char[]"/>  <see cref="T:IEnumerable{char}"/>
        ///     <see cref="T:bytes[]"/> <see cref="T:IEnumerable{byte}"/>
        /// </typeparam>
        /// <param name="tinSource">plain string, char[], byte[], IEnumerable{char}, IEnumerable{bytes}</param>
        /// <param name="cryptKey">Unique deterministic key for either generating the mix of symmetric cipher algorithms in the crypt pipeline 
        /// and unique crypt key for each symmetric cipher algorithm in each stage of the pipe</param>
        /// <param name="hashIv">hashed key Iv</param>
        /// <param name="encoding"><see cref="EncodingType"/> type for encoding encrypted bytes back in plain text></param>
        /// <param name="zipBefore">Zip bytes with <see cref="ZipType"/> before passing them in encrypted stage pipeline. <see cref="ZipTypeExtensions.Zip(ZipType, byte[])"/></param>
        /// <param name="kayHash"><see cref="KeyHash"/> hashing key algorithm</param>
        /// <param name="cmode2"></param>
        /// <returns>encrypted generic type</returns>
        /// <exception cref="CException">is thrown on unknown type</exception>
        public static new TRet EncrpytT<TRet, TIn>(TIn tinSource, string cryptKey, string hashIv,
            EncodingType encoding = EncodingType.Base64, ZipType zipBefore = ZipType.None,
            KeyHash kayHash = KeyHash.Hex, CipherMode2 cmode2 = CipherMode2.ECB)
        {
            byte[] stringBytes = new List<byte>().ToArray();
            // construct symmetric cipher pipeline with cryptKey, keyIv, encopding, zipBefore, keyHash and cmode2
            AeadCipherPipe cipherPipe = new AeadCipherPipe(cryptKey, hashIv, encoding, zipBefore, kayHash, cmode2, true);

            if (tinSource is string inString)   // Transform string to bytes
                stringBytes = Encoding.UTF8.GetBytes(inString);
            else if (tinSource is char[] chars)
                stringBytes = Encoding.UTF8.GetBytes(new string(chars));
            else if (tinSource is IEnumerable<char> charsIEnumerable)
                stringBytes = Encoding.UTF8.GetBytes(new string(charsIEnumerable.ToArray()));
            else if (tinSource is byte[] inBytes)
                stringBytes = inBytes;
            else if (tinSource is IEnumerable<byte> bytesEnumerable)
                stringBytes = bytesEnumerable.ToArray();
            else throw new CException($"Unknown type Exception, type {typeof(TIn)} is not supported.");

            // zip if requested
            byte[] zippedBytes = (zipBefore != ZipType.None) ? zipBefore.Zip(stringBytes) : stringBytes;
            // encrypt in a marry go round way
            byte[] encryptedBytes = cipherPipe.MerryGoRoundEncrpyt(zippedBytes, cryptKey, hashIv, cmode2);
            // encode after encryption pipe
            String encryptedString = encoding.GetEnCoder().Encode(encryptedBytes);

            TRet result = default(TRet);
            if (typeof(TRet) == typeof(string))
                result = (TRet)(object)encryptedString;
            else if (typeof(TRet) == typeof(char[]))
                result = (TRet)(object)encryptedString.ToCharArray();
            else if (typeof(TRet) == typeof(IEnumerable<char>))
                result = (TRet)(object)encryptedString.ToCharArray();
            else if (typeof(TRet) == typeof(byte[]))
                result = (TRet)(object)System.Text.Encoding.UTF8.GetBytes(encryptedString);
            else if (typeof(TRet) == typeof(IEnumerable<byte>))
                result = (TRet)(object)System.Text.Encoding.UTF8.GetBytes(encryptedString);
            else throw new CException($"Unknown type Exception, type {typeof(TRet)} is not supported.");

            return result;
        }

        /// <summary>
        ///  DecrpytT generic decryption method
        /// </summary>
        /// <typeparam name="TRet">return type 
        ///     <see cref="T:string"/>
        ///     <see cref="T:char[]"/>  <see cref="T:IEnumerable{char}"/>
        ///     <see cref="T:bytes[]"/> <see cref="T:IEnumerable{byte}"/>
        /// </typeparam>
        /// <typeparam name="TIn"></typeparam>
        /// <param name="tinSource">encrypted message</param>
        /// <param name="cryptKey">Unique deterministic key for either generating the mix of symmetric cipher algorithms in the crypt pipeline 
        /// and unique crypt key for each symmetric cipher algorithm in each stage of the pipe</param>
        /// <param name="decoding"><see cref="EncodingType"/> type for encoding encrypted bytes back in plain text></param>
        /// <param name="unzipAfter"><see cref="ZipType"/> and <see cref="ZipTypeExtensions.Unzip(ZipType, byte[])"/></param>
        /// <param name="keyHash"><see cref="KeyHash"/> hashing key algorithm</param>
        /// <param name="cmode2"><see cref="CipherMode2"/></param>
        /// <returns>Decrypted generic TRet</returns>
        /// <exception cref="CException">is thrown on unknown type</exception>
        public static new TRet DecrpytT<TRet, TIn>(TIn tinSource, string cryptKey, string hashIv,
                EncodingType decoding = EncodingType.Base64, ZipType unzipAfter = ZipType.None,
                KeyHash keyHash = KeyHash.Hex, CipherMode2 cmode2 = CipherMode2.ECB)
        {

            hashIv = hashIv ?? keyHash.Hash(cryptKey);
            byte[] stringBytes = new List<byte>().ToArray();
            // create symmetric cipher pipe for decryption with crypt key and pass pipeString as out param
            AeadCipherPipe cPipe = new AeadCipherPipe(cryptKey, hashIv, decoding, unzipAfter, keyHash, cmode2, true);
            string pipeString = cPipe.PipeString;
            string incomingEncoded = string.Empty;

            if (tinSource is string inString)
                incomingEncoded = inString;
            else if (tinSource is char[] chars)
                incomingEncoded = chars.ToString();
            else if (tinSource is IEnumerable<char> charsIEnumerable)
                incomingEncoded = new string(charsIEnumerable.ToArray());
            else if (tinSource is byte[] inBytes)
                incomingEncoded = System.Text.Encoding.UTF8.GetString(inBytes);
            else if (tinSource is IEnumerable<byte> bytesEnumerable)
                incomingEncoded = System.Text.Encoding.UTF8.GetString(bytesEnumerable.ToArray());
            else throw new CException($"Unknown type Exception, type {typeof(TIn)} is not supported.");

            // get bytes from encrypted encoded string dependent on the encoding type (uu, base64, base32,..)
            byte[] cipherBytes = decoding.GetEnCoder().Decode(incomingEncoded);
            // staged decryption of bytes
            byte[] intermediatBytes = cPipe.DecrpytRoundGoMerry(cipherBytes, cryptKey, keyHash.Hash(cryptKey), cmode2);
            // Unzip after if necessary
            byte[] decryptedBytes = (unzipAfter != ZipType.None) ? unzipAfter.Unzip(intermediatBytes) : intermediatBytes;

            TRet result = default(TRet);
            if (typeof(TRet) == typeof(string))
                result = (TRet)(object)System.Text.Encoding.UTF8.GetString(decryptedBytes);
            else if (typeof(TRet) == typeof(char[]))
                result = (TRet)(object)System.Text.Encoding.UTF8.GetString(decryptedBytes).ToCharArray();
            else if (result is IEnumerable<char> charsEnumerable)
                result = (TRet)(object)System.Text.Encoding.UTF8.GetString(decryptedBytes).ToCharArray();
            else if (typeof(TRet) == typeof(byte[]))
                result = (TRet)(object)decryptedBytes;
            else if (result is IEnumerable<byte> bytesIEnumerable)
                result = (TRet)(object)decryptedBytes;
            else throw new CException($"Unknown type Exception, type {typeof(TRet)} is not supported.");

            return result;
        }


        #endregion static members EncryptBytesFast DecryptBytesFast

        #region multiple rounds en-de-cryption

        /// <summary>
        /// MerryGoRoundEncrpyt starts merry to go arround from left to right in clock hour cycle
        /// </summary>
        /// <param name="inBytes">plain <see cref="T:byte[]"/> to encrypt</param>
        /// <param name="secretKey">user secret key to use for all symmetric cipher algorithms in the pipe</param>
        /// <param name="hashIv">hash key iv relational to secret key</param>
        /// <param name="cmode2"><see cref="CipherMode2"/></param>
        /// <returns>encrypted byte[]</returns>
        public override byte[] MerryGoRoundEncrpyt(byte[] inBytes, string secretKey, string hashIv, CipherMode2 cmode2)
        {
            if (InPipe == null || inPipe.Length == 0)   // return immideate, when zero round cipher merry go round
                return inBytes;

            if (string.IsNullOrEmpty(secretKey) && string.IsNullOrEmpty(cipherKey))
                secretKey = "";
            string hash = hashIv ?? "";
            if (string.IsNullOrEmpty(hash) && !string.IsNullOrEmpty(secretKey))
                hash = KHash.Hash(secretKey);
            cipherKey = string.IsNullOrEmpty(secretKey) ? cipherKey : secretKey;
            cipherHash = hash;
            CMode2 = cmode2;

#if STAGE_DICT_PIPE_DBG
                stageDictionary = new Dictionary<AeadCipherEnum, byte[]>();
#endif
            byte[] encryptedBytes = new byte[inBytes.Length];
            foreach (AeadCipherEnum cipher in InPipe)
            {
                encryptedBytes = EncryptBytesFast(inBytes, cipher, cipherKey, cipherHash, KHash, CMode2);
                inBytes = encryptedBytes;
#if STAGE_DICT_PIPE_DBG
                    stageDictionary.Add(cipher, encryptedBytes);
#endif
            }

            return encryptedBytes;
        }

        /// <summary>
        /// DecrpytRoundGoMerry against clock turn -
        /// starts merry to turn arround from right to left against clock hour cycle 
        /// </summary>
        /// <param name="cipherBytes">encrypted byte array</param>
        /// <param name="secretKey">user secret key, normally email address</param>
        /// <param name="hashIv">hash relational to secret kay</param>
        /// <param name="cmode2"><see cref="CipherMode2"/></param>
        /// <returns><see cref="T:byte[]"/> plain bytes</returns>
        public override byte[] DecrpytRoundGoMerry(byte[] cipherBytes, string secretKey, string hashIv, CipherMode2 cmode2)
        {
            if (OutPipe == null || OutPipe.Length == 0) // when 0 rounds carusell, return immideate inBytes
                return cipherBytes;

            if (string.IsNullOrEmpty(secretKey) && string.IsNullOrEmpty(cipherKey))
                secretKey = "";
            string hash = hashIv ?? "";
            if (string.IsNullOrEmpty(hash) && !string.IsNullOrEmpty(secretKey))
                hash = KHash.Hash(secretKey);
            cipherKey = string.IsNullOrEmpty(secretKey) ? cipherKey : secretKey;
            cipherHash = hash;
            CMode2 = cmode2;

#if STAGE_DICT_PIPE_DBG
                 stageDictionary = new Dictionary<AeadCipherEnum, byte[]>();
#endif
            byte[] decryptedBytes = new byte[cipherBytes.Length];
            foreach (AeadCipherEnum cipher in OutPipe)
            {
                decryptedBytes = DecryptBytesFast(cipherBytes, cipher, cipherKey, cipherHash, KHash, cmode2);
                cipherBytes = decryptedBytes;
#if STAGE_DICT_PIPE_DBG
                    stageDictionary.Add(cipher, cipherBytes);
#endif
            }

            return decryptedBytes;
        }


        #endregion multiple rounds en-de-cryption

        #region graphics bmp creation


#pragma warning disable CA1416 // Validate platform compatibility

        /// <summary>
        /// GenerateEncryptPipeImage - generates image for symmetric cipher encryption pipeline
        /// </summary>
        /// <returns><see cref="Image">the image</see></returns>
        public override Image GenerateEncryptPipeImage()
        {
            System.Drawing.Bitmap mergeimg = new Bitmap(Properties.Resource.BlankEncrypt_640x108, new Size(Constants.PIPE_IMG_WIDTH, Constants.PIPE_IMG_HEIGHT)), ximage;
            System.Drawing.Bitmap gifStartImage = new Bitmap(Properties.Resource.BlankEncrypt_640x108, new Size(Constants.PIPE_IMG_WIDTH, Constants.PIPE_IMG_HEIGHT));
            List<Bitmap> bitmaps = new List<Bitmap>();

            string bmpName = "";
            int w = Constants.PIPE_IMG_WIDTH_OFFSET, offset = 0, startset = 0;
            if (this.ZType != ZipType.None)
            {
                using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(mergeimg))
                {
                    w = Constants.PIPE_IMG_WIDTH_OFFSET;
                    ximage = new Bitmap(Properties.Resource.block_arrow_right_zip, new Size(64, 64));
                    g.DrawImage(ximage, new System.Drawing.Rectangle(0, 20, w, 64));
                    string drawString = this.ZType.ToString();
                    Font drawFont = new Font("Microsoft Sans Serif", 12, FontStyle.Bold);
                    SolidBrush drawBrush = new SolidBrush(ColorTranslator.FromHtml("#df0fef"));
                    float x = offset + 1.0F;
                    float y = 2.5F;
                    StringFormat drawFormat = new StringFormat();
                    drawFormat.FormatFlags = StringFormatFlags.FitBlackBox;
                    g.DrawString(drawString, drawFont, drawBrush, x, y, drawFormat);
                    offset += w;
                    startset += w;
                }
                gifStartImage = new Bitmap(mergeimg, Constants.PIPE_IMG_WIDTH, Constants.PIPE_IMG_HEIGHT);
                bitmaps.Add(gifStartImage);
            }

            startset = offset;

            for (int i = 0; (i < this.InPipe.Length); i++)
            {
                using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(mergeimg))
                {
                    w = Constants.PIPE_IMG_WIDTH_OFFSET;
                    AeadCipherEnum cipher = this.InPipe[i];
                    char ch = cipher.GetCipherChar();
                    bmpName = $"AeadArrow{i:x1}";
                    // if (cipher.IsWrapCipher())
                    // bmpName = $"WrapArrow{i:x1}";

                    object obj = Properties.Resource.ResourceManager.GetObject(bmpName, CultureInfo.CurrentCulture);
                    ximage = new Bitmap(((System.Drawing.Bitmap)(obj)));
                    g.DrawImage(ximage, new System.Drawing.Rectangle(offset, 20, w, 64));
                    offset += w;
                }
                if (gifStartImage == null)
                    gifStartImage = new Bitmap(mergeimg, Constants.PIPE_IMG_WIDTH, Constants.PIPE_IMG_HEIGHT);
                bitmaps.Add(new Bitmap(mergeimg, Constants.PIPE_IMG_WIDTH, Constants.PIPE_IMG_HEIGHT));
            }

            offset = startset;

            using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(mergeimg))
            {
                for (int i = 0; (i < this.InPipe.Length); i++)
                {
                    Color color = (i < 5) ? ColorTranslator.FromHtml("#0000ee") : ColorTranslator.FromHtml("#0000dd");
                    string drawString = this.InPipe[i].ToString();
                    Font drawFont = new Font("Microsoft Sans Serif", 12, FontStyle.Regular);
                    SolidBrush drawBrush = new SolidBrush(color);
                    float x = offset;
                    float y = 2F + ((i % 4) * 23.0F);
                    switch (i)
                    {
                        case 0: y = 0.5F; break;
                        case 1: x = offset - 1.0F; y = 79F; break;
                        case 2: x = offset - 1.5F; y = 2F; break;
                        case 3: x = offset - 2.0F; y = 80F; break;
                        case 4: x = offset - 2.5F; y = 4F; break;
                        case 5: x = offset - 3.0F; y = 80F; break;
                        case 6: x = offset - 3.5F; y = 0.5F; break;
                        case 7: x = offset - 4.0F; y = 79F; break;
                        default: y = 1F + ((i % 4) * 23.0F); break;
                    }
                    StringFormat drawFormat = new StringFormat();
                    drawFormat.FormatFlags = StringFormatFlags.FitBlackBox;
                    g.DrawString(drawString, drawFont, drawBrush, x, y, drawFormat);
                    offset += w;
                }
            }

            if (this.EncodeType != EncodingType.None)
            {
                using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(mergeimg))
                {
                    w = Constants.PIPE_IMG_WIDTH_OFFSET;
                    ximage = new Bitmap(Properties.Resource.encoding_right_end_0, new Size(64, 64));
                    g.DrawImage(ximage, new System.Drawing.Rectangle(offset, 20, w, 64));
                    string drawString = this.EncodeType.ToString();
                    Font drawFont = new Font("Microsoft Sans Serif", 11, FontStyle.Bold);
                    SolidBrush drawBrush = new SolidBrush(ColorTranslator.FromHtml("#bf0fef"));
                    float x = offset + 1.0F;
                    float y = 4.0F;
                    StringFormat drawFormat = new StringFormat();
                    drawFormat.FormatFlags = StringFormatFlags.FitBlackBox;
                    g.DrawString(drawString, drawFont, drawBrush, x, y, drawFormat);
                }
            }

            bitmaps.Add(new Bitmap(mergeimg, Constants.PIPE_IMG_WIDTH, Constants.PIPE_IMG_HEIGHT));
            gifStartImage = new Bitmap(mergeimg, Constants.PIPE_IMG_WIDTH, Constants.PIPE_IMG_HEIGHT);

            #region commented out animated gif encoder
            using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(gifStartImage))
            {
                Color gcol = ColorTranslator.FromHtml("#90b0a0");
                string gString = this.CipherBytesString;
                Font gFont = new Font("Microsoft Sans Serif", 10, FontStyle.Regular);
                SolidBrush gBrush = new SolidBrush(gcol);
                float gx = 0.0F;
                float gy = 93.0F;
                StringFormat gFormat = new StringFormat();
                gFormat.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(gString, gFont, gBrush, gx, gy, gFormat);


                Color scol = ColorTranslator.FromHtml("#809070");
                string sString = this.PipeString;
                Font sFont = new Font("Microsoft Sans Serif", 11, FontStyle.Regular);
                SolidBrush sBrush = new SolidBrush(scol);
                float sx = 570.0F;
                float sy = 70.5F;
                StringFormat sFormat = new StringFormat();
                sFormat.FormatFlags = StringFormatFlags.DisplayFormatControl;
                g.DrawString(sString, sFont, sBrush, sx, sy, sFormat);
            }
            #endregion commented out animated gif encoder

            return gifStartImage;
        }

        /// <summary>
        /// GenerateDecryptPipeImage generates an image for decrypt symmetric cipher pipeline 
        /// </summary>
        /// <returns><see cref="Image">the image</see></returns>
        public override Image GenerateDecryptPipeImage()
        {
            System.Drawing.Bitmap mergeimg = new Bitmap(Properties.Resource.BlankDecrypt_640x108, new Size(Constants.PIPE_IMG_WIDTH, Constants.PIPE_IMG_HEIGHT)), ximage;
            // mergeimg = new Bitmap(Constants.PIPE_IMG_WIDTH,  Constants.PIPE_IMG_HEIGHT);
            string bmpName = "";
            using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(mergeimg))
            {
                int w = Constants.PIPE_IMG_WIDTH_OFFSET, offset = 0, startset = 0;
                if (this.EncodeType != EncodingType.None)
                {
                    w = Constants.PIPE_IMG_WIDTH_OFFSET;
                    ximage = new Bitmap(Properties.Resource.encoding_right_0, new Size(64, 64));
                    g.DrawImage(ximage, new System.Drawing.Rectangle(offset, 20, w, 64));
                    string drawString = this.EncodeType.ToString();
                    Font drawFont = new Font("Microsoft Sans Serif", 12, FontStyle.Regular);
                    SolidBrush drawBrush = new SolidBrush(ColorTranslator.FromHtml("#fa0ade"));
                    float x = offset + 0.5F;
                    float y = 2.5F;
                    StringFormat drawFormat = new StringFormat();
                    drawFormat.FormatFlags = StringFormatFlags.FitBlackBox;
                    g.DrawString(drawString, drawFont, drawBrush, x, y, drawFormat);
                    offset += w;
                    startset += w;
                }

                for (int i = 0; (i < this.OutPipe.Length); i++)
                {
                    w = Constants.PIPE_IMG_WIDTH_OFFSET;
                    int r = Constants.PIPE_REVERSE_FROM - i;

                    AeadCipherEnum cipher = this.OutPipe[i];
                    char ch = cipher.GetCipherChar();
                    bmpName = $"AeadArrow{i:x1}";

                    // if (cipher.IsWrapCipher())
                    //  bmpName = $"WrapArrow{i:x1}";

                    object obj = Properties.Resource.ResourceManager.GetObject(bmpName, CultureInfo.CurrentCulture);
                    ximage = new Bitmap(((System.Drawing.Bitmap)(obj)), new Size(64, 64));
                    g.DrawImage(ximage, new System.Drawing.Rectangle(offset, 20, w, 64));
                    offset += w;
                }

                offset = startset;
                for (int i = 0; (i < this.OutPipe.Length); i++)
                {
                    w = Constants.PIPE_IMG_WIDTH_OFFSET;
                    int r = Constants.PIPE_REVERSE_FROM - i;
                    Color color = (i < 4) ? ColorTranslator.FromHtml("#2200aa") : ColorTranslator.FromHtml("#0000dd");
                    string drawString = this.OutPipe[i].ToString();
                    Font drawFont = new Font("Microsoft Sans Serif", 11, FontStyle.Regular);
                    SolidBrush drawBrush = new SolidBrush(color);
                    float x = offset + 2.0F;
                    float y = 1.5F + ((i % 4) * 23.0F);
                    switch (i)
                    {
                        case 0: y = 1.5F; y = 2.5F; break;
                        case 1: x = offset - 1.0F; y = 79F; break;
                        case 2: x = offset - 1.5F; y = 1F; break;
                        case 3: x = offset - 2.0F; y = 81F; break;
                        case 4: x = offset - 2.5F; y = 2F; break;
                        case 5: x = offset - 3.0F; y = 80F; break;
                        case 6: x = offset - 3.5F; y = 1.0F; break;
                        case 7: x = offset - 4.0F; y = 79F; break;
                        default: y = 1F + ((i % 4) * 23.0F); break;
                    }
                    StringFormat drawFormat = new StringFormat();
                    drawFormat.FormatFlags = StringFormatFlags.NoWrap;
                    g.DrawString(drawString, drawFont, drawBrush, x, y, drawFormat);
                    offset += w;
                }

                if (this.ZType != ZipType.None)
                {
                    w = Constants.PIPE_IMG_WIDTH_OFFSET;
                    ximage = new Bitmap(Properties.Resource.compress_right_end_0, new Size(64, 64));
                    g.DrawImage(ximage, new System.Drawing.Rectangle(offset, 20, w, 64));
                    string drawString = this.ZType.GetUnzipString();
                    Font drawFont = new Font("Microsoft Sans Serif", 12, FontStyle.Regular);
                    SolidBrush drawBrush = new SolidBrush(ColorTranslator.FromHtml("#fa0ade"));
                    float x = offset + 2.4F;
                    float y = 3.8F;
                    StringFormat drawFormat = new StringFormat();
                    drawFormat.FormatFlags = StringFormatFlags.FitBlackBox;
                    g.DrawString(drawString, drawFont, drawBrush, x, y, drawFormat);
                    offset += w;
                }

                #region comment
                Color gcol = ColorTranslator.FromHtml("#90b0a0");
                string gString = this.CipherBytesString;
                Font gFont = new Font("Microsoft Sans Serif", 10, FontStyle.Regular);
                SolidBrush gBrush = new SolidBrush(gcol);
                float gx = 0.0F;
                float gy = 93.0F;
                StringFormat gFormat = new StringFormat();
                gFormat.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(gString, gFont, gBrush, gx, gy, gFormat);

                Color scol = ColorTranslator.FromHtml("#809070");
                string sString = this.PipeString;
                Font sFont = new Font("Microsoft Sans Serif", 11, FontStyle.Regular);
                SolidBrush sBrush = new SolidBrush(scol);
                float sx = 570.0F;
                float sy = 70.5F;
                StringFormat sFormat = new StringFormat();
                sFormat.FormatFlags = StringFormatFlags.DisplayFormatControl;
                g.DrawString(sString, sFont, sBrush, sx, sy, sFormat);
                #endregion comment

            }

            return mergeimg;
        }

#pragma warning restore CA1416 // Validate platform compatibility

        #endregion graphics bmp creation

        #region old code out commented
        //public static CipherEnum SymmCipherToCipher(SymmCipherEnum sCipher)
        //{
        //    return sCipher.ToCipherEnum();
        //}
        #endregion old code out commented

    }

}
