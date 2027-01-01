using System.ComponentModel;
using System.Globalization;
using System.Text;

namespace HexEdit;

public class Chunk : INotifyPropertyChanged
{

	#region Constructor

	public Chunk(ChunkType type, int start, byte[] bytes)
	{
		Type = type;
		Start = start;
		Length = bytes.Length;

		int codePoint = -1;

		switch (type)
		{
			case ChunkType.Utf8Character:
				codePoint = DecodeUtf8(bytes);
				break;

			case ChunkType.Utf16leCharacter:
				codePoint = DecodeUtf16le(bytes);
				break;

			case ChunkType.Utf16beCharacter:
				codePoint = DecodeUtf16be(bytes);
				break;

			case ChunkType.Utf32leCharacter:
				codePoint = DecodeUtf32le(bytes);
				break;

			case ChunkType.Utf32beCharacter:
				codePoint = DecodeUtf32be(bytes);
				break;
		}

		if (CharacterType(type))
		{
			if (FileEncoding.ValidUnicodeCharacter(codePoint))
			{
				UnicodeCharacter = codePoint;
			}
			else
			{
				Type = ChunkType.None;
			}
		}
	}

	private bool CharacterType(ChunkType type)
	{
		return type.In([
			ChunkType.Utf8Character,
			ChunkType.Utf16beCharacter,
			ChunkType.Utf16leCharacter,
			ChunkType.Utf32beCharacter,
			ChunkType.Utf32leCharacter,
		]);
	}

	#endregion

	#region Overrides

	public override string ToString()
	{
		return $"{Start} - {Length}   {Type}";
	}

	#endregion

	#region Properties

	public ChunkType Type { get; internal set; } = ChunkType.None;

	public int Start { get; internal set; }

	public int UnicodeCharacter
	{
		get;
		internal set
		{
			Debug.Assert(FileEncoding.ValidUnicodeCharacter(value));

			field = value;
			IsCombiningCharacter = IsCombiningMark(Char.ConvertFromUtf32(value), 0);
		}
	} = -1;

	public int Length { get; private set; }

	public int End
	{
		get
		{
			return Start + Length - 1;
		}
	}

	public bool IsCombiningCharacter { get; private set; }

	public string PreviewString => Preview.Text;

	internal (string Text, bool IsMarker) Preview
	{
		get
		{
			if (Type is ChunkType.Utf8Bom or ChunkType.Utf16leBom or ChunkType.Utf16beBom
				or ChunkType.Utf32leBom or ChunkType.Utf32beBom)
			{
				return ("BOM", true);
			}

			if (!Rune.TryCreate(UnicodeCharacter, out Rune rune))
				return ("[UNKNOWN]", false);

			return UnicodeCharacter switch
			{
				'\r' => ("CR", true),
				'\n' => ("LF", true),
				'\t' => ("TAB", true),
				' ' => ("SP", true),
				_ when Rune.IsWhiteSpace(rune) => ($"U+{UnicodeCharacter:X4}", true),
				_ => (rune.ToString(), false),
			};
		}
	}

	public string Description
	{
		get
		{
			switch (Type)
			{
				case ChunkType.Utf8Bom:
					return Type.ToString();

				case ChunkType.Utf16leBom:
					return Type.ToString();

				case ChunkType.Utf16beBom:
					return Type.ToString();

				case ChunkType.Utf32leBom:
					return Type.ToString();

				case ChunkType.Utf32beBom:
					return Type.ToString();

				case ChunkType.Utf8Character:
					return Type.ToString();

				case ChunkType.Utf16leCharacter:
					return Type.ToString();

				case ChunkType.Utf16beCharacter:
					return Type.ToString();

				case ChunkType.Utf32leCharacter:
					return Type.ToString();

				case ChunkType.Utf32beCharacter:
					return Type.ToString();

			}

			return "";
		}
	}

	public bool IsValidCharacter
	{
		get
		{
			if (CharacterType(Type))
			{
				if (FileEncoding.ValidUnicodeCharacter(UnicodeCharacter))
				{
					return true;
				}
			}

			return false;
		}
	}

	#endregion

	#region Methods

	private int DecodeUtf8(byte[] bytes)
	{
		int character = 0;
		if (bytes.Length == 1)
		{
			character = bytes[0] & 0b0111_1111;
		}
		else if (bytes.Length == 2)
		{
			character = bytes[0] & 0b0001_1111;
		}
		else if (bytes.Length == 3)
		{
			character = bytes[0] & 0b0000_1111;
		}
		else if (bytes.Length == 4)
		{
			character = bytes[0] & 0b0000_0111;
		}

		int i = 0;
		while (++i < bytes.Length)
		{
			character <<= 6;
			character |= bytes[i] & 0b0011_1111;
		}

		return character;
	}

	private int DecodeUtf16le(byte[] bytes)
	{
		if (bytes.Length == 2)
		{
			return bytes[1] << 8 | bytes[0];
		}
		else // 4 byte surrogate pair character
		{
			int highSurrogate = bytes[1] << 8 | bytes[0];
			int lowSurrogate = bytes[3] << 8 | bytes[2];

			highSurrogate -= 0xD800;
			highSurrogate *= 0x400;
			lowSurrogate -= 0xDC00;

			return highSurrogate + lowSurrogate + 0x10000;
		}
	}

	private int DecodeUtf16be(byte[] bytes)
	{
		if (bytes.Length == 2)
		{
			return bytes[0] << 8 | bytes[1];
		}
		else // 4 byte surrogate pair character
		{
			int highSurrogate = bytes[0] << 8 | bytes[1];
			int lowSurrogate = bytes[2] << 8 | bytes[3];

			highSurrogate -= 0xD800;
			highSurrogate *= 0x400;
			lowSurrogate -= 0xDC00;

			return highSurrogate + lowSurrogate + 0x10000;
		}
	}

	private int DecodeUtf32le(byte[] bytes)
	{
		int i = BitConverter.ToInt32(bytes, 0);

		return i;
	}

	private int DecodeUtf32be(byte[] bytes)
	{
		int i = bytes[0] << 24 | bytes[1] << 16 | bytes[2] << 8 | bytes[3];

		return i;
	}

	static bool IsCombiningMark(string text, int index)
	{
		var category = CharUnicodeInfo.GetUnicodeCategory(text, index);
		return category == UnicodeCategory.NonSpacingMark
				|| category == UnicodeCategory.SpacingCombiningMark
				|| category == UnicodeCategory.EnclosingMark;
	}

	#endregion

	#region INotifyPropertyChanged

	public event PropertyChangedEventHandler PropertyChanged;

	public void OnPropertyChanged(string name)
	{
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
	}

	#endregion

}
