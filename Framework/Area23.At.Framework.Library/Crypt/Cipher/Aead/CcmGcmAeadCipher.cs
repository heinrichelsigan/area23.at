using Area23.At.Framework.Library.Crypt.Cipher;
using Area23.At.Framework.Library.Crypt.EnDeCoding;
using Area23.At.Framework.Library.Crypt.Hash;
using Area23.At.Framework.Library.Util;
using Area23.At.Framework.Library.Static;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Engines;
using Org.BouncyCastle.Crypto.Modes;
using Org.BouncyCastle.Crypto.Parameters;
using System.Text;
using System;

namespace Area23.At.Framework.Library.Crypt.Cipher.Aead
{
    
    /// <summary>
    /// CcmAeadCipher and GcmAeadCipher 
    /// </summary>
    public class CcmGcmAeadCipher
    {

        public static byte[] ccmAEADNoPaddingEncrypt(ICipherParameters parameters, byte[] plainTextData)
        {
            ParamStruct paramS = CryptHelper.GetKeyIvParams(parameters);
            
            IBlockCipher symmetricBlockCipher = new AesEngine();
            int macSize = 8 * symmetricBlockCipher.GetBlockSize();
            byte[] nonce = new byte[12];
            byte[] associatedText = Constants.CCM_MAC_BYTES;
            // byte[] ivNonce = paramS.ivBytes.Length == 0 ? Encoding.UTF8.GetBytes(Constants.AUTHOR_IV) : paramS.ivBytes;
            byte[] ivNonce = Constants.CCM_MAC_BYTES;
            Array.Copy(ivNonce, nonce, nonce.Length);
            
            AeadParameters keyParamAead = new AeadParameters(paramS.keyParameter, macSize, nonce, associatedText);
            CcmBlockCipher cipherMode = new CcmBlockCipher(symmetricBlockCipher);
            cipherMode.Init(true, keyParamAead);
            cipherMode.ProcessBytes(plainTextData, 0, plainTextData.Length, null, 0);

            int outputSize = cipherMode.GetOutputSize(0);
            byte[] cipherTextData = new byte[outputSize];
            cipherMode.DoFinal(cipherTextData, 0);
            return cipherTextData;
        }

        public static byte[] ccmAEADNoPaddingDecrypt(ICipherParameters parameters, byte[] cipherTextData)
        {
            ParamStruct paramS = CryptHelper.GetKeyIvParams(parameters);
            
            IBlockCipher symmetricBlockCipher = new AesEngine();
            int macSize = 8 * symmetricBlockCipher.GetBlockSize();
            byte[] nonce = new byte[12];
            byte[] associatedText = Constants.CCM_MAC_BYTES;
            // byte[] ivNonce = paramS.ivBytes.Length == 0 ? Encoding.UTF8.GetBytes(Constants.AUTHOR_IV) : paramS.ivBytes;
            byte[] ivNonce = Constants.CCM_MAC_BYTES;
            Array.Copy(ivNonce, nonce, nonce.Length);
           
            AeadParameters keyParamAead = new AeadParameters(paramS.keyParameter, macSize, nonce, associatedText);
            CcmBlockCipher cipherMode = new CcmBlockCipher(symmetricBlockCipher);
            cipherMode.Init(false, keyParamAead);
            cipherMode.ProcessBytes(cipherTextData, 0, cipherTextData.Length, null, 0);

            int outputSize = cipherMode.GetOutputSize(0);
            byte[] plainTextData = new byte[outputSize];

            cipherMode.DoFinal(plainTextData, 0);

            return plainTextData;

        }


        public static byte[] gcmAEADEncrypt(ICipherParameters cipherParameters, byte[] plainTextData)
        {
            ParamStruct paramS = CryptHelper.GetKeyIvParams(cipherParameters);
            
            IBlockCipher cipher = new AesEngine();
            int macSize = 8 * cipher.GetBlockSize();
            // byte[] nonce = paramS.ivBytes.Length == 0 ? Encoding.UTF8.GetBytes(Constants.AUTHOR_IV) : paramS.ivBytes;
            byte[] nonce = Constants.GCM_MAC_BYTES;
            byte[] associatedText = Constants.GCM_MAC_BYTES;
            
            AeadParameters keyParamAead = new AeadParameters(paramS.keyParameter, macSize, nonce, associatedText);
            GcmBlockCipher cipherMode = new GcmBlockCipher(cipher);
            cipherMode.Init(true, keyParamAead);

            int outputSize = cipherMode.GetOutputSize(plainTextData.Length);
            byte[] cipherTextData = new byte[outputSize];
            int result = cipherMode.ProcessBytes(plainTextData, 0, plainTextData.Length, cipherTextData, 0);
            cipherMode.DoFinal(cipherTextData, result);
            return cipherTextData;
        }
        
        
        public static byte[] gcmAEADDecrypt(ICipherParameters cipherParameters, byte[] cipherTextData)
        {
            ParamStruct paramS = CryptHelper.GetKeyIvParams(cipherParameters);
            
            IBlockCipher cipher = new AesEngine();
            int macSize = 8 * cipher.GetBlockSize();
            // byte[] nonce =  paramS.ivBytes.Length == 0 ? Encoding.UTF8.GetBytes(Constants.AUTHOR_IV) : paramS.ivBytes;
            byte[] nonce = Constants.GCM_MAC_BYTES;
            byte[] associatedText = Constants.GCM_MAC_BYTES;
            
            AeadParameters keyParamAead = new AeadParameters(paramS.keyParameter, macSize, nonce, associatedText);
            GcmBlockCipher cipherMode = new GcmBlockCipher(cipher);
            cipherMode.Init(false, keyParamAead);

            int outputSize = cipherMode.GetOutputSize(cipherTextData.Length);
            byte[] plainTextData = new byte[outputSize];
            int result = cipherMode.ProcessBytes(cipherTextData, 0, cipherTextData.Length,
            plainTextData, 0);
            cipherMode.DoFinal(plainTextData, result);
            return plainTextData;
        }

    }

}
