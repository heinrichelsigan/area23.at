/*
using Area23.At.Framework.Library.Util;
using Area23.At.Framework.Library.Static;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Parameters;

namespace Area23.At.Framework.Library.Crypt.Cipher
{

  public class ParamStruct
  {
      public byte[] keyBytes = new byte[32];
      public byte[] ivBytes = new byte[32];
      public KeyParameter keyParameter;
      public ParametersWithIV keyIvParameter;

      public ICipherParameters CipherParameters { get; set; }

      /// <summary>
      /// parameterless standard ctor default
      /// </summary>
      public ParamStruct()
      {
          keyBytes = new byte[0];
          ivBytes = new byte[0];
          keyParameter = null;
          keyIvParameter = null;
          CipherParameters = null;
      }

      public ParamStruct(byte[] keyed) : this()
      {
          keyBytes = keyed;
          keyParameter = new KeyParameter(keyBytes);
          CipherParameters = keyParameter;
      }

      public ParamStruct(byte[] keyed, byte[] hashed) : this()
      {
          keyBytes = keyed;
          ivBytes = hashed;
          keyParameter = new KeyParameter(keyBytes);
          CipherParameters = keyParameter;
          if (ivBytes != null && ivBytes.Length > 0)
          {
              keyIvParameter = new ParametersWithIV(keyParameter, ivBytes);
              CipherParameters = keyIvParameter;
          }
      }

      public ParamStruct(byte[] keyed, int keyLen, byte[] hashed, int ivLen) : this()
      {
          keyBytes = keyed;
          if (keyLen > 0 && keyLen < keyBytes.Length)
              keyBytes = keyed.StretchCutToLength(keyLen);
          ivBytes = hashed;
          if (ivLen > 0 && ivLen < ivBytes.Length)
              ivBytes = hashed.StretchCutToLength(ivLen);

          keyParameter = new KeyParameter(keyBytes);
          CipherParameters = keyParameter;
          if (ivBytes != null && ivBytes.Length > 0)
          {
              keyIvParameter = new ParametersWithIV(keyParameter, ivBytes);
              CipherParameters = keyIvParameter;
          }

      }

  }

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

      public string AlgorithmName
      {
          get => Cipher.ToString();
          // don't use the setter
          private set => Cipher = (CipherEnum)Enum.Parse(typeof(CipherEnum), value);
      }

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

      public int BlockSize => this.BlockCipher.GetBlockSize();

      public int KeyLen { get; internal set; }

      public int IvLen { get; internal set; }

      public IBlockCipher BlockCipher { get; set; }

      public IStreamCipher StreamCipher { get; set; }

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
          Size = 256;
          KeyLen = 32;
          IvLen = 32;
          Mode = "ECB";
          CMode2 = CipherModeExtensions.defaultCipherMode2;
          BlockCipher = new AesEngine();
          KeyHashing = KeyHash.Hex;            
      }

      /// <summary>
      /// constructs a object with correct <see cref="Mode"/>, <see cref="BlockSize"/>, <see cref="KeyLen"/>
      /// for parameter <see cref="Cipher"/>
      /// </summary>
      /// <param name="cipherAlgo"><see cref="CipherEnum"/></param>
      public CryptParams(CipherEnum cipherAlgo) : this()
      {
          Cipher = cipherAlgo;
          // SetCipherEngine(cipherAlgo);
      }


      public CryptParams(CipherEnum cipherAlgo, string key, string hash, KeyHash keyHash, CipherMode2 cmode = CipherMode2.ECB) : 
          this()
      {
          Cipher = cipherAlgo;
          Key = key;
          KeyHashing = keyHash;
          Hash = (string.IsNullOrEmpty(hash)) ? keyHash.Hash(key) : hash;
          keyed = Encoding.UTF8.GetBytes(Key);
          hashed = Encoding.UTF8.GetBytes(Hash);
          CMode2 = cmode;
          Mode = cmode.ToString();

          // SetCipherEngine(cipherAlgo);
          CipherParameters = SetCipherParameters(false);            
      }


      public CryptParams(CipherEnum cipherAlgo, string key, KeyHash keyHash, CipherMode2 cmode = CipherMode2.ECB) :
          this(cipherAlgo, key, keyHash.Hash(key), keyHash, cmode) { }

      /// <summary>
      /// constructs a <see cref="CryptParams"/> object by <see cref="CipherEnum"/>
      /// with additional <see cref="Key"/> and <see cref="Hash"/>
      /// </summary>
      /// <param name="cipherAlgo"><see cref="CipherEnum"/></param>
      /// <param name="key">secret key</param>
      /// <param name="hash">corresponding key hash</param>
      public CryptParams(CipherEnum cipherAlgo, string key, string hash) : 
          this(cipherAlgo, key, hash, KeyHash.Hex) { }


      /// <summary>
      /// Constructs instance via another object instance
      /// </summary>
      /// <param name="cryptParams">another instance</param>
      public CryptParams(CryptParams cryptParams) : 
          this(cryptParams.Cipher, cryptParams.Key, cryptParams.Hash, cryptParams.KeyHashing) { }

      #endregion Constructors

      #region helper members


      public ICipherParameters SetCipherParameters(bool keyOnly = false)
      {
          KeyParameter keyParam  = new KeyParameter(keyed);
          CipherParameters = (keyOnly) ? keyParam : new ParametersWithIV(keyParam, hashed);

          return CipherParameters;
      }

      public ICipherParameters SetBlockSizeKeyIvLen(int blockSize = 128,int keyLen = 16, int ivLen = 16,  bool keyOnly = false)
      {
          Size = (blockSize < 1) ? 256 : blockSize;
          KeyLen = (keyLen < 1) ? 32 : keyLen;
          IvLen = (ivLen < 0) ? 32 : ivLen;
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
*/