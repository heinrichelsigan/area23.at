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
        private KeyParameter keyParameter;
        private bool encryption = true;
        private int result;

        /// <summary>MacSize for Mac</summary>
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

        /// <summary>IvSize for length of initialization vector</summary>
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


        #region IAeadCipher interface

        /// <summary>The name of the algorithm this cipher implements.</summary>
        public string AlgorithmName => aeadCiph.AlgorithmName;

        /// <summary>
        /// Init initalizes <see cref="AeadCipher" /> with <see cref="ICipherParameters" /> 
        /// </summary>
        /// <param name="forEncryption"> true if we are setting up for encryption, false otherwise.</param>
        /// <param name="parameters"><see cref="ICipherParameters">the necessary parameters for the underlying cipher</see> to be initialised.</param>
        public void Init(bool forEncryption, ICipherParameters parameters)
        {
            encryption = forEncryption;
            SetAllParams(parameters);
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

       
        /// <summary>Process a single byte of data.</summary>
        /// <param name="input">The byte to be processed.</param>
        /// <param name="outBytes">The output buffer.</param>
        /// <param name="outOff">The offset into the output buffer.</param>
        /// <returns>The number of bytes written to the output buffer.</returns>
        /// <exception cref="DataLengthException">If the output buffer is too small.</exception>
        public int ProcessByte(byte input, byte[] outBytes, int outOff) =>
            aeadCiph.ProcessByte(input, outBytes, outOff);


        /// <summary>Process a sequence of bytes from the input buffer.</summary>
        /// <param name="inBytes">The input buffer.</param>
        /// <param name="inOff">The offset into the input buffer.</param>
        /// <param name="len">The length of data to process.</param>
        /// <param name="outBytes">The output buffer.</param>
        /// <param name="outOff">The offset into the output buffer.</param>
        /// <returns>The number of bytes written to the output buffer.</returns>
        /// <exception cref="DataLengthException">If the output buffer is too small.</exception>
        public int ProcessBytes(byte[] inBytes, int inOff, int len, byte[] outBytes, int outOff) =>
            aeadCiph.ProcessBytes(inBytes, inOff, len, outBytes, outOff);
        
        /// <summary>Finish the operation, generating or verifying the MAC.</summary>
        /// <param name="outBytes">The output buffer for remaining data and/or MAC.</param>
        /// <param name="outOff">The offset into the output buffer.</param>
        /// <returns>Number of bytes written to the output buffer.</returns>
        /// <exception cref="InvalidOperationException">If the cipher is in an inappropriate state.</exception>
        /// <exception cref="InvalidCipherTextException">If the MAC check fails.</exception>
        public int DoFinal(byte[] outBytes, int outOff) => aeadCiph.DoFinal(outBytes, outOff);

       
        /// <summary>Return the Message Authentication Code (MAC) generated or verified by the cipher.</summary>
        /// <returns>A byte array containing the MAC Block.</returns>
        public byte[] GetMac() => aeadCiph.GetMac();

        /// <summary>Return the size of the output buffer required for a ProcessBytes call with <paramref name="len"/> bytes.</summary>
        /// <param name="len">Input length.</param>
        /// <returns>The space required for ProcessBytes with len bytes of input.</returns>
        public int GetUpdateOutputSize(int len) => aeadCiph.GetUpdateOutputSize(len);

        /// <summary>Return the size of the output buffer required for a ProcessBytes plus a DoFinal call with <paramref name="len"/> bytes.</summary>
        /// <param name="len">Input length.</param>
        /// <returns>The space required for ProcessBytes and DoFinal with len bytes of input.</returns>
        public int GetOutputSize(int len) => aeadCiph.GetOutputSize(len);

        /// <summary>
        /// Reset the cipher to the same state as it was after the last init (if there was one).
        /// </summary>
        public void Reset() => aeadCiph.Reset();

        #endregion IAeadCipher interface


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
        /// <param name="cparams"><see cref="CryptParams" /></param>
        /// <exception cref="ArgumentException">When any other thenn Aead Cipher</exception>
        public AeadCipher(CryptParams cparams)
        {
            ICipherParameters cipherParameters = cparams.SetCipherParameters(true);
            switch (cparams.Cipher)
            {
                case CipherEnum.AesCcm:
                    cparams.AeadCipher = AeadCipherEnum.AesCcm;
                    break;
                case CipherEnum.AesGcm:
                    cparams.AeadCipher = AeadCipherEnum.AesGcm;
                    break;
                case CipherEnum.Ascon:
                    cparams.AeadCipher = AeadCipherEnum.Ascon;
                    break;
                case CipherEnum.AsconAead128:
                    cparams.AeadCipher = AeadCipherEnum.AsconAead128;
                    break;
                case CipherEnum.ChachaPoly:
                    cparams.AeadCipher = AeadCipherEnum.ChachaPoly;
                    break;
                default:
                    break;
            }


            switch (cparams.AeadCipher)
            {
                case AeadCipherEnum.AesCcm:
                    cipherParameters = cparams.SetKeyIvLen(32, 16, true);
                    blockCiph = new AesEngine();
                    aeadCiph = new CcmBlockCipher(blockCiph);
                    break;
                case AeadCipherEnum.AesGcm:
                    cipherParameters = cparams.SetKeyIvLen(32, 16, true);
                    blockCiph = new AesEngine();
                    aeadCiph = new GcmBlockCipher(blockCiph);
                    break;
                case AeadCipherEnum.Ascon:
                    cipherParameters = cparams.SetKeyIvLen(16, 16, true);
                    aeadCiph = new AsconEngine(AsconEngine.AsconParameters.ascon128a);
                    break;
                case AeadCipherEnum.AsconAead128:
                    aeadCiph = new AsconAead128();
                    cipherParameters = cparams.SetKeyIvLen(16, 16, true);
                    break;
                case AeadCipherEnum.ChachaPoly:
                    aeadCiph = new ChaCha20Poly1305();
                    cipherParameters = cparams.SetKeyIvLen(32, 32, true);
                    break;
                default:
                    throw new ArgumentException($"CipherEnum {cparams.Cipher} isn't an AEAD Cipher", "cparams.Cipher");
            }

            SetAllParams(cipherParameters);

        }

        /// <summary>
        /// ctor that automatically initializes Cipher Engine for encryption / decryption with params
        /// </summary>
        /// <param name="cryptParameters"><see cref="CryptParams" /> </param>
        /// <param name="forEncryption">true for encryption, false for decryption, default to true</param>
        public AeadCipher(CryptParams cryptParameters, bool forEncryption = true)
            : this(cryptParameters)
        {
            this.Init(forEncryption, cryptParameters.CipherParameters);
        }

        internal void SetAllParams(ICipherParameters ciphParams)
        {
            KeyParameter keyParam;
            if (ciphParams is KeyParameter)
                keyParameter = ((KeyParameter)ciphParams);
            if (ciphParams is ParametersWithIV)
                keyParameter = ((KeyParameter)(((ParametersWithIV)ciphParams).Parameters));

            //            keyParameter = new KeyParameter(keyParam.GetKey());
            Nonce = new byte[IvSize];
            Array.Copy(Constants.CCM_MAC_BYTES, 0, Nonce, 0, IvSize);
            AssociatedText = Constants.GCM_MAC_BYTES;
            aeadParams = new AeadParameters(keyParameter, MacSize, Nonce, AssociatedText);
        }

        /// <summary>
        /// Encrypt encrypts a byte[]
        /// </summary>
        /// <param name="plainData"><see cref="T:byte[]" /></param>
        /// <returns><see cref="T:byte[]">encrypted cipher data</see></returns>
        public byte[] Encrypt(byte[] plainData)
        {
            byte[] macBytes = aeadCiph.GetMac();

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
            byte[] macBytes = aeadCiph.GetMac();

            int outputSize = aeadCiph.GetOutputSize(cipherData.Length);
            byte[] plainData = new byte[outputSize];
            int result = aeadCiph.ProcessBytes(cipherData, 0, cipherData.Length, plainData, 0);
            aeadCiph.DoFinal(plainData, result);
            return plainData;
        }

    }

}
