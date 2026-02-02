namespace MicroTracker.Models;
public class ChartBar
{
    public string Label { get; set; }        // Название (Пн, Вт или 14:00)
    public double Value { get; set; }        // Сырое значение
    public double HeightRequest { get; set; } // Высота столбца
    public Color Color { get; set; }         // Цвет столбца
    public string ValueLabel { get; set; }   // Текст поверх/под столбцом (например "85%")
}