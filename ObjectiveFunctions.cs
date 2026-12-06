namespace TabuSearchApp;

// Здесь будут находиться выбранные для семестровой работы функции.
// Пока используется только временный демонстрационный пример.
public static class ObjectiveFunctions
{
    public static double Demo(double[] point)
    {
        // f(x) = (x^2 - 4)^2 + x
        // На сетке [-4; 4] с шагом 1: x = 2 — локальный минимум, x = -2 — глобальный.
        double x = point[0];
        double t = x * x - 4;
        return t * t + x;
    }
}
