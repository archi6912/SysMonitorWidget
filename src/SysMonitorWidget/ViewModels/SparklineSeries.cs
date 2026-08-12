using System.Collections.ObjectModel;
using System.Collections.Specialized;

namespace SysMonitorWidget.ViewModels;

/// <summary>
/// Коллекция точек графика с пакетным обновлением. Обычный ObservableCollection на связке
/// Clear() + N×Add() поднимает N+1 событий CollectionChanged, а SparklineControl перерисовывает
/// себя на каждое — то есть ~61 перерисовка на строку за тик вместо одной. ReplaceAll меняет
/// содержимое молча и поднимает единственное событие Reset.
/// </summary>
public sealed class SparklineSeries : ObservableCollection<float>
{
    public void ReplaceAll(IEnumerable<float> values)
    {
        Items.Clear();
        foreach (var value in values)
        {
            Items.Add(value);
        }
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }
}
