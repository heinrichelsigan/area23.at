using Area23.At.Framework.Library.Crypt.Cipher;
using Area23.At.Framework.Library.Crypt.EnDeCoding;
using Area23.At.Framework.Library.Crypt.Hash;
using Area23.At.Framework.Library.Util;
using Area23.At.Framework.Library.Static;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Engines;
using System;

namespace Area23.At.Framework.Library.Crypt.Cipher.Wrap
{

    /// <summary>
    /// Wrap Cipher reroutes static en- / decrypt
    /// </summary>
    public class WrapCipher : IWrapper
    {
        protected bool forWrap = true, initialised = false;
        internal WrapCipherEnum wrapCipher;
        internal IWrapper wrapEngine;
        internal ICipherParameters cipherParameters;
        int blockSize = 8;

        #region  IWrapper interface

        public string AlgorithmName => wrapEngine.AlgorithmName;

        public void Init(bool forWrapping, ICipherParameters parameters)
        {
            forWrap = forWrapping;
            wrapEngine.Init(forWrap, parameters);
            initialised = true;
        }

        public byte[] Wrap(byte[] input, int inOff, int length)
        {
            if (forWrap)
            {
                return wrapEngine.Wrap(input, inOff, length);
            }
            else
            {
                return wrapEngine.Unwrap(input, inOff, length);
            }
        }

        public byte[] Unwrap(byte[] input, int inOff, int length)
        {
            if (!forWrap)
            {
                return wrapEngine.Unwrap(input, inOff, length);
            }
            else
            {
                return wrapEngine.Wrap(input, inOff, length);
            }
        }

        #endregion  IWrapper interface

        public WrapCipher(CryptParams cryptParams, bool forWrapping)
        {
            wrapCipher = cryptParams.WrapCipher;
            SetEngineParamsForWrapping(cryptParams, forWrapping);
        }


        /// <summary>
        /// SetEngineParamsForWrapping sets wrap engine and key iv parameters
        /// </summary>
        /// <param name="cparams"><see cref="CryptParams" /></param>
        /// <param name="forWrapping"></param>
        /// <exception cref="ArgumentException"></exception>
        public void SetEngineParamsForWrapping(CryptParams cparams, bool forWrapping = true)
        {
            blockSize = 8;

            switch (cparams.Cipher)
            {
                case CipherEnum.AesWrapPad:
                    cparams.WrapCipher = WrapCipherEnum.AesWrapPad;
                    break;
                case CipherEnum.AriaWrapPad:
                    cparams.WrapCipher = WrapCipherEnum.AriaWrapPad;
                    break;
                case CipherEnum.CamelliaWrap:
                    cparams.WrapCipher = WrapCipherEnum.CamelliaWrap;
                    break;
                case CipherEnum.Des3Wrap:
                    cparams.WrapCipher = WrapCipherEnum.Des3Wrap;
                    break;
                case CipherEnum.DstuWrap:
                    cparams.WrapCipher = WrapCipherEnum.DstuWrap;
                    break;
                case CipherEnum.RC2Wrap:
                    cparams.WrapCipher = WrapCipherEnum.RC2Wrap;
                    break;
                case CipherEnum.Rfc3394Wrap:
                    cparams.WrapCipher = WrapCipherEnum.Rfc3394Wrap;
                    break;
                case CipherEnum.Rfc3211Wrap:
                    cparams.WrapCipher = WrapCipherEnum.Rfc3211Wrap;
                    break;
                case CipherEnum.Rfc5649Wrap:
                    cparams.WrapCipher = WrapCipherEnum.Rfc5649Wrap;
                    break;
                case CipherEnum.SeedWrap:
                    cparams.WrapCipher = WrapCipherEnum.SeedWrap;
                    break;
                default:
                    break;
            }

            wrapCipher = cparams.WrapCipher;

            switch (cparams.WrapCipher)
            {
                case WrapCipherEnum.AesWrapPad:
                    cipherParameters = cparams.SetBlockSizeKeyIvLen(128, 16, 4, false);
                    wrapEngine = new AesWrapPadEngine();
                    break;
                case WrapCipherEnum.AriaWrapPad:
                    cipherParameters = cparams.SetKeyIvLen(16, 4, false);
                    wrapEngine = new AriaWrapPadEngine();
                    break;
                case WrapCipherEnum.CamelliaWrap:
                    cipherParameters = cparams.SetKeyIvLen(16, 8, false);
                    wrapEngine = new CamelliaWrapEngine();
                    break;
                case WrapCipherEnum.Des3Wrap:
                    cipherParameters = cparams.SetBlockSizeKeyIvLen(128, 16, 8, !forWrapping);
                    wrapEngine = new DesEdeWrapEngine();
                    break;
                case WrapCipherEnum.DstuWrap:
                    cipherParameters = cparams.SetBlockSizeKeyIvLen(128, 32, 16, true);
                    blockSize = cparams.Size;
                    wrapEngine = new Dstu7624WrapEngine(blockSize);
                    break;
                case WrapCipherEnum.RC2Wrap:
                    cipherParameters = cparams.SetBlockSizeKeyIvLen(128, 16, 8, !forWrapping);
                    wrapEngine = new RC2WrapEngine();
                    break;
                case WrapCipherEnum.Rfc3394Wrap:
                    cipherParameters = cparams.SetKeyIvLen(16, 8, false);
                    IBlockCipher skipJackCipher = new SkipjackEngine();
                    wrapEngine = new Rfc3394WrapEngine(skipJackCipher);
                    break;
                case WrapCipherEnum.Rfc3211Wrap:
                    cipherParameters = cparams.SetBlockSizeKeyIvLen(128, 32, 16, false);
                    IBlockCipher twoFishCipher = new TwofishEngine();
                    wrapEngine = new Rfc3211WrapEngine(twoFishCipher);
                    break;
                case WrapCipherEnum.Rfc5649Wrap:
                    cipherParameters = cparams.SetKeyIvLen(16, 4, false);
                    IBlockCipher aesBlockCipher = new AesEngine();
                    wrapEngine = new Rfc5649WrapEngine(aesBlockCipher);
                    break;
                case WrapCipherEnum.SeedWrap:
                    cipherParameters = cparams.SetKeyIvLen(16, 8, false);
                    wrapEngine = new SeedWrapEngine();
                    break;
                default:
                    ArgumentException argEx =
                        new ArgumentException($"Unsupported wrap cipher {wrapCipher}", "cparams");
                    Area23Log.LogOriginMsgEx("WrapCipher", $"Unsupported wrap cipher {wrapCipher}", argEx);

                    throw argEx;
            }

            blockSize = cparams.Size;


            Init(forWrapping, cipherParameters);

        }


        /// <summary>
        /// Wraps plainData to wrapped data
        /// </summary>
        /// <param name="cryptParams"><see cref="CryptParams" /></param>
        /// <param name="plainData">plain bytes data</param>
        /// <returns>wrapped data</returns>
        /// <exception cref="Exception"></exception>
        public byte[] Encrypt(CryptParams cryptParams, byte[] plainData)
        {
            if (wrapEngine == null || !initialised)
                SetEngineParamsForWrapping(cryptParams, true);
            return Encrypt(plainData);
        }

        /// <summary>
        /// Unwraps wrapped data to plain data
        /// </summary>
        /// <param name="cryptParams"><see cref="CryptParams" /></param>
        /// <param name="cipherData"></param>
        /// <returns>unwrapped data</returns>
        /// <exception cref="Exception"></exception>
        public byte[] Decrypt(CryptParams cryptParams, byte[] cipherData)
        {
            if (wrapEngine == null || !initialised)
                SetEngineParamsForWrapping(cryptParams, false);
            return Decrypt(cipherData);
        }


        /// <summary>
        /// Wraps plainData to wrapped data with initialized engine
        /// </summary>
        /// <param name="plainData">plain bytes data</param>
        /// <returns>wrapped data</returns>
        /// <exception cref="Exception"></exception>
        public byte[] Encrypt(byte[] plainData)
        {
            if (wrapEngine == null || !initialised)
                throw new CException("WrapCipher.Encrypt: wrapEngine not initialized");

            int restlen = (blockSize - (plainData.Length % blockSize));
            int fullLen = (restlen < blockSize) ? (plainData.Length + restlen) : plainData.Length;
            byte[] unwrapped = new byte[fullLen];
            if (fullLen > plainData.Length)
            {
                unwrapped = plainData.FillWithZeros(fullLen);
            }

            byte[] wrapped = wrapEngine.Wrap(unwrapped, 0, fullLen);

            return wrapped;
        }


        /// <summary>
        /// Unwraps wrapped data to plain data with initialized engine
        /// </summary>
        /// <param name="cipherData">wrapped data</param>
        /// <returns>Unwrapped wrapped data as plain data</returns>
        /// <exception cref="CException"></exception>
        public byte[] Decrypt(byte[] cipherData)
        {
            if (wrapEngine == null || !initialised)
                throw new CException("WrapCipher.Decrypt: wrapEngine not initialized");

            int restlen = (blockSize - (cipherData.Length % blockSize));
            int fullLen = (restlen < blockSize) ? (cipherData.Length + restlen) : cipherData.Length;
            byte[] wrappedData = new byte[fullLen];
            if (fullLen > cipherData.Length)
            {
                wrappedData = cipherData.FillWithZeros(fullLen);
            }

            byte[] unwrapped = new byte[fullLen];
            try
            {
                unwrapped = wrapEngine.Unwrap(cipherData, 0, cipherData.Length);
            }
            catch (Exception exWrap)
            {
                Area23Log.LogOriginMsgEx("WrapCipher", $"{exWrap.GetType()} in Decryot / (Unwrap:", exWrap, 2);
                unwrapped = wrapEngine.Unwrap(wrappedData, 0, cipherData.Length);
            }

            return EnDeCodeHelper.GetBytesTrimNulls(unwrapped);
        }



    }

}
