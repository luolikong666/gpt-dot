using System.Windows;
using System.Windows.Media;

internal sealed partial class Scene
{
	// Pixel shapes use a centred origin, so different case and descenders stay on one baseline.
	private static Geometry BuildPixels(string bits, int columns, double sx, double sy)
	{
		int rows = bits.Length / columns;
		var shape = new GeometryGroup { FillRule = FillRule.Nonzero };
		for (int y = 0; y < rows; y++)
		{
			int x = 0;
			while (x < columns)
			{
				if (bits[y * columns + x] == '0') { x++; continue; }
				int start = x++;
				while (x < columns && bits[y * columns + x] == '1') x++;
				shape.Children.Add(new RectangleGeometry(new Rect((start - columns * 0.5) * sx,
					(y - rows * 0.5) * sy, (x - start) * sx, sy)));
			}
		}
		shape.Freeze();
		return shape;
	}

	private static class PixelFont
	{
		// Original 5 x 7 forms. Named keys and punctuation use their normal WPF outlines.
		private static readonly Geometry[] Forms = MakeForms();

		private static Geometry[] MakeForms()
		{
			var forms = new Geometry[128];
			forms['0'] = Letter("01110100011001110101110011000101110");
			forms['1'] = Letter("00100011000010000100001000010001110");
			forms['2'] = Letter("01110100010000100010001000100011111");
			forms['3'] = Letter("11110000010000101110000010000111110");
			forms['4'] = Letter("00010001100101010010111110001000010");
			forms['5'] = Letter("11111100001000011110000011000101110");
			forms['6'] = Letter("00110010001000011110100011000101110");
			forms['7'] = Letter("11111000010001000100010000100001000");
			forms['8'] = Letter("01110100011000101110100011000101110");
			forms['9'] = Letter("01110100011000101111000010001001100");
			forms['A'] = Letter("01110100011000111111100011000110001");
			forms['B'] = Letter("11110100011000111110100011000111110");
			forms['C'] = Letter("01110100011000010000100001000101110");
			forms['D'] = Letter("11110100011000110001100011000111110");
			forms['E'] = Letter("11111100001000011110100001000011111");
			forms['F'] = Letter("11111100001000011110100001000010000");
			forms['G'] = Letter("01110100011000010111100011000101111");
			forms['H'] = Letter("10001100011000111111100011000110001");
			forms['I'] = Letter("01110001000010000100001000010001110");
			forms['J'] = Letter("00111000100001000010000101001001100");
			forms['K'] = Letter("10001100101010011000101001001010001");
			forms['L'] = Letter("10000100001000010000100001000011111");
			forms['M'] = Letter("10001110111010110101100011000110001");
			forms['N'] = Letter("10001110011100110101100111001110001");
			forms['O'] = Letter("01110100011000110001100011000101110");
			forms['P'] = Letter("11110100011000111110100001000010000");
			forms['Q'] = Letter("01110100011000110001101011001001101");
			forms['R'] = Letter("11110100011000111110101001001010001");
			forms['S'] = Letter("01111100001000001110000010000111110");
			forms['T'] = Letter("11111001000010000100001000010000100");
			forms['U'] = Letter("10001100011000110001100011000101110");
			forms['V'] = Letter("10001100011000110001100010101000100");
			forms['W'] = Letter("10001100011000110101101011010101010");
			forms['X'] = Letter("10001100010101000100010101000110001");
			forms['Y'] = Letter("10001100010101000100001000010000100");
			forms['Z'] = Letter("11111000010001000100010001000011111");
			forms['a'] = Letter("00000000000111000001011111000101111");
			forms['b'] = Letter("10000100001011011001100011000111110");
			forms['c'] = Letter("00000000000111110000100001000001111");
			forms['d'] = Letter("00001000010110110011100011000101111");
			forms['e'] = Letter("00000000000111010001111111000001110");
			forms['f'] = Letter("00110010010100011100010000100001000");
			forms['g'] = Letter("00000011111000110001011110000101110");
			forms['h'] = Letter("10000100001011011001100011000110001");
			forms['i'] = Letter("00100000000110000100001000010001110");
			forms['j'] = Letter("00010000000011000010000101001001100");
			forms['k'] = Letter("10000100001001010100110001010010010");
			forms['l'] = Letter("01100001000010000100001000010001110");
			forms['m'] = Letter("00000000001101010101101011010110101");
			forms['n'] = Letter("00000000001011011001100011000110001");
			forms['o'] = Letter("00000000000111010001100011000101110");
			forms['p'] = Letter("00000111101000110001111101000010000");
			forms['q'] = Letter("00000011111000110001011110000100001");
			forms['r'] = Letter("00000000001011011001100001000010000");
			forms['s'] = Letter("00000000000111110000011100000111110");
			forms['t'] = Letter("01000010001110001000010000100100110");
			forms['u'] = Letter("00000000001000110001100011001101101");
			forms['v'] = Letter("00000000001000110001100010101000100");
			forms['w'] = Letter("00000000001000110001101011010101010");
			forms['x'] = Letter("00000000001000101010001000101010001");
			forms['y'] = Letter("00000100011000110001011110000101110");
			forms['z'] = Letter("00000000001111100010001000100011111");
			return forms;
		}

		private static Geometry Letter(string bits) => BuildPixels(bits, 5, 4.9, 4.7);

		internal static Geometry Find(string text)
		{
			return text.Length == 1 && text[0] < Forms.Length ? Forms[text[0]] : null;
		}
	}
}
