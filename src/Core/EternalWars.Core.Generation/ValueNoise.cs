using EternalWars.Core.Domain.Common;

namespace EternalWars.Core.Generation;

/// <summary>Random values in −1 … 1 on a lattice, blended smoothly between.</summary>
internal sealed class ValueNoise
{
    private readonly double[] _values;
    private readonly int _stride;

    private readonly int _spacing;

    public ValueNoise(GameRandom random, int width, int height, int spacing)
    {
        _spacing = spacing;
        _stride = (width / spacing) + 2;
        var rows = (height / spacing) + 2;
        _values = new double[_stride * rows];
        for (var i = 0; i < _values.Length; i++)
        {
            _values[i] = (random.Next(2001) / 1000.0) - 1;
        }
    }

    public double At(int cx, int cy)
    {
        var (x, fx) = (cx / _spacing, Smooth((double)(cx % _spacing) / _spacing));
        var (y, fy) = (cy / _spacing, Smooth((double)(cy % _spacing) / _spacing));
        var top = Lerp(Value(x, y), Value(x + 1, y), fx);
        var bottom = Lerp(Value(x, y + 1), Value(x + 1, y + 1), fx);
        return Lerp(top, bottom, fy);
    }

    private static double Smooth(double t) => t * t * (3 - (2 * t));

    private double Value(int x, int y) => _values[(y * _stride) + x];

    private static double Lerp(double a, double b, double t) => a + ((b - a) * t);
}
