using Area23.At.Framework.Library.Crypt.Cipher;
using Area23.At.Framework.Library.Crypt.EnDeCoding;
using Area23.At.Framework.Library.Crypt.Hash;
using Area23.At.Framework.Library.Util;
using Area23.At.Framework.Library.Static;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Engines;
using Org.BouncyCastle.Crypto.Fpe;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Crypto.Utilities;
using System.Security.Cryptography;
using System.Text;

namespace Area23.At.Framework.Library.Crypt.Cipher.Aead
{

    /// <summary>
    /// ff3_1FPE Encrypt / Decrypt functions
    /// </summary>
    public class FF3_1_FPE
    {

        const string CQR_TWEAK = "cqrxseu";

        #region en-/decrypt

        public static char[] ff3_1FPEEncrypt(ICipherParameters cipherParameters, char[] alphabet, char[] plainTextData)
        {
            ParamStruct paramS = CryptHelper.GetKeyIvParams(cipherParameters);
            // Create a mapper from our alphabet to indexs   
            IAlphabetMapper alphabetMapper = new BasicAlphabetMapper(alphabet);
            // Create FpeParameter object         
            // byte[] tweak = (paramS.ivBytes.Length == 0) ? Encoding.UTF8.GetBytes(CQR_TWEAK) : paramS.ivBytes.StretchCutToLength(7);
            byte[] tweak = Encoding.UTF8.GetBytes(CQR_TWEAK);
            
            FpeParameters fpeKeyParam = new FpeParameters(paramS.keyParameter, alphabetMapper.Radix, tweak);
            IBlockCipher cipher = new AesEngine();
            FpeFf3_1Engine cipherMode = new FpeFf3_1Engine(cipher);
            cipherMode.Init(true, fpeKeyParam);

            byte[] cipherTextData = new byte[plainTextData.Length];
            byte[] convertedPlainTextData = alphabetMapper.ConvertToIndexes(plainTextData);

            int result = cipherMode.ProcessBlock(convertedPlainTextData, 0,
            convertedPlainTextData.Length, cipherTextData, 0);
            char[] convertedCipherTextData = alphabetMapper.ConvertToChars(cipherTextData);
            
            return convertedCipherTextData;
        }
        
        public static char[] ff3_1FPEDecrypt(ICipherParameters cipherParameters, char[] alphabet, char[] cipherTextData)
        {
            ParamStruct paramS = CryptHelper.GetKeyIvParams(cipherParameters);
            
            IAlphabetMapper alphabetMapper = new BasicAlphabetMapper(alphabet);
            // byte[] tweak = (paramS.ivBytes.Length == 0)  ? Encoding.UTF8.GetBytes(CQR_TWEAK) : paramS.ivBytes.StretchCutToLength(7);
            byte[] tweak = Encoding.UTF8.GetBytes(CQR_TWEAK);
            
            FpeParameters fpeKeyParam = new FpeParameters(paramS.keyParameter, alphabetMapper.Radix, tweak);
            IBlockCipher cipher = new AesEngine();
            FpeFf3_1Engine cipherMode = new FpeFf3_1Engine(cipher);
            cipherMode.Init(false, fpeKeyParam);

            byte[] plainTextData = new byte[cipherTextData.Length];
            byte[] convertedCipherTextData = alphabetMapper.ConvertToIndexes(cipherTextData);

            int result = cipherMode.ProcessBlock(convertedCipherTextData, 0,
            convertedCipherTextData.Length, plainTextData, 0);
            char[] convertedPlainTextData = alphabetMapper.ConvertToChars(plainTextData);
           
            return convertedPlainTextData;
        }
        
        #endregion en-/decrypt

    }

}