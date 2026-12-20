using Area23.At.Framework.Library.Crypt.Cipher;
using Area23.At.Framework.Library.Crypt.EnDeCoding;
using Area23.At.Framework.Library.Crypt.Hash;
using Area23.At.Framework.Library.Static;
using Area23.At.Framework.Library.Util;
using Org.BouncyCastle.Cms;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Engines;
using Org.BouncyCastle.Crypto.Modes;
using Org.BouncyCastle.Crypto.Parameters;
using System;
using System.Text;

namespace Area23.At.Framework.Library.Crypt.Cipher.Aead
{

    /// <summary>
    /// Aead generic cipher that reroutes static encrypt / decrypt
    /// </summary>
    public class AeadCipher : IAeadCipher
    {
        internal readonly IAeadCipher aeadCiph;
        private readonly IBlockCipher blockCiph;
        private AeadParameters aeadParams;
        private ParamStruct paramS;
        private bool encryption = true;
        private int result;

        public int MacSize
        {
            get
            {
                if (aeadCiph != null)
                {
                    if (aeadCiph is AsconAead128 || aeadCiph is AsconEngine)
                        return (8 * 16); // (8 * 20); 
                    if ((blockCiph != null) && (aeadCiph is CcmBlockCipher || aeadCiph is GcmBlockCipher))
                        return blockCiph.GetBlockSize() * 8;
                    if (aeadCiph is ChaCha20Poly1305)
                        return 128;
                }

                return 256;
            }
        }
        public int IvSize
        {
            get
            {
                if (aeadCiph != null)
                {
                    if (aeadCiph is ChaCha20Poly1305 || aeadCiph is CcmBlockCipher || aeadCiph is GcmBlockCipher)
                        return 12;
                    if (aeadCiph is AsconAead128 || aeadCiph is AsconEngine)
                        return 16;
                }
                return 16;
            }
        }
        public byte[] Nonce { get; private set; }
        public byte[] AssociatedText { get; internal set; }

        /// <summary>
        /// Obsolete: don't use this parameterless ctor, because it only initializes a totally void entity
        /// </summary>
        [Obsolete("Don't use this parameterless constructor, because it only initializes a totally void entity", false)]
        public AeadCipher()
        {
            blockCiph = null;
            aeadCiph = null;
        }

        /// <summary>
        /// Standard ctor with one argument needed for proper initialization to set <see cref="IAeadCipher"/>
        /// </summary>
        /// <param name="cipher"><see cref="CipherEnum" /></param>
        /// <exception cref="ArgumentException">When any other thenn Aead Cipher</exception>
        public AeadCipher(CipherEnum cipher)
        {
            switch (cipher)
            {
                case CipherEnum.AesCcm:
                    blockCiph = new AesEngine();
                    aeadCiph = new CcmBlockCipher(blockCiph);
                    break;
                case CipherEnum.AesGcm:
                    blockCiph = new AesEngine();
                    aeadCiph = new GcmBlockCipher(blockCiph);
                    break;
                case CipherEnum.Ascon:
                    aeadCiph = new AsconEngine(AsconEngine.AsconParameters.ascon128a);
                    break;
                case CipherEnum.AsconAead128:
                    aeadCiph = new AsconAead128();
                    break;
                case CipherEnum.ChachaPoly:
                    aeadCiph = new ChaCha20Poly1305();
                    break;
                default:
                    throw new ArgumentException($"CipherEnum {cipher} isn't an AEAD Cipher", "cipher");
            }

            Nonce = new byte[IvSize];
            AssociatedText = Constants.GCM_MAC_BYTES;

        }

        /// <summary>
        /// ctor that automatically initializes Cipher Engine for encryption / decryption with params
        /// </summary>
        /// <param name="cipher"><see cref="CipherEnum">type of Cipher</see></param>
        /// <param name="ciphParams"><see cref="ICipherParameters" /> </param>
        /// <param name="forEncryption">true for encryption, false for decryption, default to true</param>
        public AeadCipher(CipherEnum cipher, ICipherParameters ciphParams, bool forEncryption = true)
            : this(cipher)
        {
            this.Init(forEncryption, ciphParams);
        }

        /// <summary>
        /// Encrypt encrypts a byte[]
        /// </summary>
        /// <param name="plainData"><see cref="T:byte[]" /></param>
        /// <returns><see cref="T:byte[]">encrypted cipher data</see></returns>
        public byte[] Encrypt(byte[] plainData)
        {
            int outputSize = aeadCiph.GetOutputSize(plainData.Length);
            byte[] cipherData = new byte[outputSize];
            result = aeadCiph.ProcessBytes(plainData, 0, plainData.Length, cipherData, 0);
            aeadCiph.DoFinal(cipherData, result);
            return cipherData;
        }


        /// <summary>
        /// Decrypt
        /// </summary>
        /// <param name="cipherData"><see cref="T:byte[]">encrypted cipher data</see></param>
        /// <returns><see cref="T:byte[]">deccrypted data</see></returns>
        /// <exception cref="Exception"></exception>
        public byte[] Decrypt(byte[] cipherData)
        {
            int outputSize = aeadCiph.GetOutputSize(cipherData.Length);
            byte[] plainData = new byte[outputSize];
            int result = aeadCiph.ProcessBytes(cipherData, 0, cipherData.Length, plainData, 0);
            aeadCiph.DoFinal(plainData, result);
            return plainData;
        }

        /// <summary>
        /// Init initalizes <see cref="AeadCipher" /> with <see cref="ICipherParameters" /> 
        /// </summary>
        /// <param name="forEncryption"> true if we are setting up for encryption, false otherwise.</param>
        /// <param name="parameters"><see cref="ICipherParameters">the necessary parameters for the underlying cipher</see> to be initialised.</param>
        public void Init(bool forEncryption, ICipherParameters parameters)
        {
            encryption = forEncryption;
            paramS = CryptHelper.GetKeyIvParams(parameters);
            // init nonce with <see cref="AeadCipher.IvSize" />
            Nonce = new byte[IvSize];
            Array.Copy(Constants.CCM_MAC_BYTES, Nonce, IvSize);

            aeadParams = new AeadParameters(paramS.keyParameter, MacSize, Nonce, AssociatedText);
            aeadCiph.Init(forEncryption, aeadParams);

        }

        /// <summary>
        /// Add a single byte to the associated data check.
        /// If the implementation supports it, this will be an online operation and will not retain the associated data.
        /// </summary>
        /// <param name="input">the byte to be processed.</param>
        public void ProcessAadByte(byte input) => aeadCiph.ProcessAadByte(input);

        /// <summary>
        /// Add a sequence of bytes to the associated data check.
        /// If the implementation supports it, this will be an online operation and will not retain the associated 
        /// </summary>
        /// <param name="inBytes">the input byte array.</param>
        /// <param name="inOff">the offset into the in array where the data to be processed starts.</param>
        /// <param name="len">the number of bytes to be processed.</param>
        public void ProcessAadBytes(byte[] inBytes, int inOff, int len) =>
            aeadCiph.ProcessAadBytes(inBytes, inOff, len);

        public int ProcessByte(byte input, byte[] outBytes, int outOff) =>
            aeadCiph.ProcessByte(input, outBytes, outOff);
     

        public int ProcessBytes(byte[] inBytes, int inOff, int len, byte[] outBytes, int outOff) =>
            aeadCiph.ProcessBytes(inBytes, inOff, len, outBytes, outOff);


        public int DoFinal(byte[] outBytes, int outOff) => aeadCiph.DoFinal(outBytes, outOff);


        public byte[] GetMac() => aeadCiph.GetMac();

        public int GetUpdateOutputSize(int len) => aeadCiph.GetUpdateOutputSize(len);

        public int GetOutputSize(int len) => aeadCiph.GetOutputSize(len);

        public void Reset() => aeadCiph.Reset();

        public string AlgorithmName => aeadCiph.AlgorithmName;
    }
}
