using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Componentes.Tareas
{
    public class ColumnaTablero : INotifyPropertyChanged
    {
        private string _nombre = string.Empty;
        private string _colorHex = "#64748B";
        private int _cantidadVisible;

        public string Nombre
        {
            get => _nombre;
            set
            {
                if (_nombre != value)
                {
                    _nombre = value;
                    OnPropertyChanged(nameof(Nombre));
                }
            }
        }

        public string ColorHex
        {
            get => _colorHex;
            set
            {
                if (_colorHex != value)
                {
                    _colorHex = value;
                    OnPropertyChanged(nameof(ColorHex));
                    OnPropertyChanged(nameof(ColorAcento));
                }
            }
        }

        public Brush ColorAcento
        {
            get
            {
                try
                {
                    return new SolidColorBrush((Color)ColorConverter.ConvertFromString(_colorHex));
                }
                catch
                {
                    return Brushes.SlateGray;
                }
            }
        }

        public int CantidadVisible
        {
            get => _cantidadVisible;
            set
            {
                if (_cantidadVisible != value)
                {
                    _cantidadVisible = value;
                    OnPropertyChanged(nameof(CantidadVisible));
                }
            }
        }

        public StackPanel PanelTarjetas { get; } = new StackPanel { MinHeight = 320 };

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged(string nombrePropiedad)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nombrePropiedad));
        }
    }

    public record ColumnaDto(string Nombre, string ColorHex);

    public record TareaDto(
        string Titulo,
        string Descripcion,
        string Estado,
        PrioridadTarea Prioridad = PrioridadTarea.Media,
        DateTime? FechaCreacion = null);

    public record EstadoTableroDto(List<ColumnaDto> Columnas, List<TareaDto> Tareas);

    public partial class TableroTareas : UserControl
    {
        private readonly ObservableCollection<ColumnaTablero> _columnas = new();

        public IReadOnlyList<ColumnaTablero> Columnas => _columnas;
        public event EventHandler<TarjetaTarea>? TarjetaSeleccionadaEnTablero;
        public event EventHandler<TarjetaTarea>? TareaSeleccionadaEnTablero;
        public event EventHandler<ColumnaTablero>? SolicitarEditarColumna;
        public event EventHandler? TableroModificado;

        public TableroTareas()
        {
            InitializeComponent();
            ItemsColumnas.ItemsSource = _columnas;
            InicializarColumnasPorDefecto();
        }

        public void InicializarColumnasPorDefecto()
        {
            _columnas.Clear();
            AgregarColumna("Pendiente", "#64748B");
            AgregarColumna("En proceso", "#2563EB");
            AgregarColumna("Hecho", "#16A34A");
        }

        public bool AgregarColumna(string nombre, string colorHex = "#64748B")
        {
            string limpio = nombre?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(limpio))
                return false;

            if (_columnas.Any(c => string.Equals(c.Nombre, limpio, StringComparison.OrdinalIgnoreCase)))
                return false;

            var columna = new ColumnaTablero
            {
                Nombre = limpio,
                ColorHex = string.IsNullOrWhiteSpace(colorHex) ? "#64748B" : colorHex.Trim()
            };

            _columnas.Add(columna);
            RefrescarAparienciaTarjetas();
            TableroModificado?.Invoke(this, EventArgs.Empty);
            return true;
        }

        public bool EditarColumna(ColumnaTablero columna, string nuevoNombre, string nuevoColorHex)
        {
            if (!_columnas.Contains(columna))
                return false;

            string limpio = nuevoNombre?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(limpio))
                return false;

            if (_columnas.Any(c => c != columna && string.Equals(c.Nombre, limpio, StringComparison.OrdinalIgnoreCase)))
                return false;

            columna.Nombre = limpio;
            columna.ColorHex = string.IsNullOrWhiteSpace(nuevoColorHex) ? columna.ColorHex : nuevoColorHex.Trim();

            foreach (var tarjeta in columna.PanelTarjetas.Children.OfType<TarjetaTarea>())
            {
                tarjeta.Estado = columna.Nombre;
            }

            RefrescarAparienciaTarjetas();
            TableroModificado?.Invoke(this, EventArgs.Empty);
            return true;
        }

        public bool EliminarColumna(ColumnaTablero columna)
        {
            if (!_columnas.Contains(columna))
                return false;

            if (_columnas.Count <= 1)
                return false;

            int indiceEliminado = _columnas.IndexOf(columna);
            var tarjetasAMover = columna.PanelTarjetas.Children.OfType<TarjetaTarea>().ToList();

            _columnas.Remove(columna);

            var columnaDestino = _columnas[Math.Min(indiceEliminado, _columnas.Count - 1)];
            foreach (var tarjeta in tarjetasAMover)
            {
                ColocarTarjetaEnColumna(tarjeta, columnaDestino);
            }

            RefrescarAparienciaTarjetas();
            TableroModificado?.Invoke(this, EventArgs.Empty);
            return true;
        }

        public void AgregarTarea(string titulo, string descripcion)
        {
            string primeraColumna = _columnas.FirstOrDefault()?.Nombre ?? "Pendiente";
            AgregarTarea(titulo, descripcion, primeraColumna, PrioridadTarea.Media, DateTime.Now);
        }

        public void AgregarTarea(
            string titulo,
            string descripcion,
            string estadoInicial,
            PrioridadTarea prioridad = PrioridadTarea.Media,
            DateTime? fechaCreacion = null)
        {
            if (string.IsNullOrWhiteSpace(titulo))
                return;

            if (_columnas.Count == 0)
                InicializarColumnasPorDefecto();

            var columnaDestino = BuscarColumna(estadoInicial) ?? _columnas.First();

            var tarjeta = new TarjetaTarea
            {
                Titulo = titulo.Trim(),
                Descripcion = descripcion?.Trim() ?? string.Empty,
                Estado = columnaDestino.Nombre,
                Prioridad = prioridad,
                FechaCreacion = fechaCreacion ?? DateTime.Now
            };

            tarjeta.AvanzarSolicitado += Tarjeta_AvanzarSolicitado;
            tarjeta.RetrocederSolicitado += Tarjeta_RetrocederSolicitado;
            tarjeta.EliminarSolicitado += Tarjeta_EliminarSolicitado;
            tarjeta.TareaSeleccionada += Tarjeta_TareaSeleccionada;

            ColocarTarjetaEnColumna(tarjeta, columnaDestino);
        }

        public void MoverTarjetaAEstado(TarjetaTarea tarjeta, string nuevoEstado)
        {
            var destino = BuscarColumna(nuevoEstado);
            if (destino is not null)
            {
                ColocarTarjetaEnColumna(tarjeta, destino);
            }
        }

        private ColumnaTablero? BuscarColumna(string? nombre)
        {
            if (string.IsNullOrWhiteSpace(nombre)) return null;
            return _columnas.FirstOrDefault(c => string.Equals(c.Nombre, nombre.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        private void ColocarTarjetaEnColumna(TarjetaTarea tarjeta, ColumnaTablero destino)
        {
            foreach (var col in _columnas)
            {
                col.PanelTarjetas.Children.Remove(tarjeta);
            }

            tarjeta.Estado = destino.Nombre;
            destino.PanelTarjetas.Children.Add(tarjeta);

            RefrescarAparienciaTarjetas();
            TableroModificado?.Invoke(this, EventArgs.Empty);
        }

        private void RefrescarAparienciaTarjetas()
        {
            for (int i = 0; i < _columnas.Count; i++)
            {
                var col = _columnas[i];
                bool puedeRetroceder = i > 0;
                bool puedeAvanzar = i < _columnas.Count - 1;

                foreach (var tarjeta in col.PanelTarjetas.Children.OfType<TarjetaTarea>())
                {
                    tarjeta.AplicarColorColumna(col.ColorHex, puedeRetroceder, puedeAvanzar);
                }

                col.CantidadVisible = col.PanelTarjetas.Children
                    .OfType<TarjetaTarea>()
                    .Count(t => t.Visibility == Visibility.Visible);
            }
        }

        public void FiltrarTareas(string textoBusqueda)
        {
            string filtro = textoBusqueda?.Trim() ?? string.Empty;

            foreach (var tarjeta in ObtenerTodasLasTarjetas())
            {
                bool coincide = string.IsNullOrEmpty(filtro)
                    || tarjeta.Titulo.Contains(filtro, StringComparison.OrdinalIgnoreCase)
                    || tarjeta.Descripcion.Contains(filtro, StringComparison.OrdinalIgnoreCase);

                tarjeta.Visibility = coincide ? Visibility.Visible : Visibility.Collapsed;
            }

            RefrescarAparienciaTarjetas();
        }

        public void LimpiarUltimaColumna()
        {
            var ultima = _columnas.LastOrDefault();
            if (ultima is null) return;

            var tarjetas = ultima.PanelTarjetas.Children.OfType<TarjetaTarea>().ToList();
            foreach (var tarjeta in tarjetas)
            {
                DesuscribirYEliminar(tarjeta);
            }

            RefrescarAparienciaTarjetas();
            TableroModificado?.Invoke(this, EventArgs.Empty);
        }

        private IEnumerable<TarjetaTarea> ObtenerTodasLasTarjetas()
        {
            return _columnas.SelectMany(c => c.PanelTarjetas.Children.OfType<TarjetaTarea>());
        }

        private void DesuscribirYEliminar(TarjetaTarea tarjeta)
        {
            tarjeta.AvanzarSolicitado -= Tarjeta_AvanzarSolicitado;
            tarjeta.RetrocederSolicitado -= Tarjeta_RetrocederSolicitado;
            tarjeta.EliminarSolicitado -= Tarjeta_EliminarSolicitado;
            tarjeta.TareaSeleccionada -= Tarjeta_TareaSeleccionada;

            foreach (var col in _columnas)
            {
                col.PanelTarjetas.Children.Remove(tarjeta);
            }
        }

        private void Tarjeta_TareaSeleccionada(object sender, RoutedEventArgs e)
        {
            if (e.OriginalSource is TarjetaTarea tarjeta)
            {
                TarjetaSeleccionadaEnTablero?.Invoke(this, tarjeta);
            }
        }

        private void Tarjeta_AvanzarSolicitado(object sender, RoutedEventArgs e)
        {
            if (e.OriginalSource is not TarjetaTarea tarjeta) return;

            var colActual = _columnas.FirstOrDefault(c => c.PanelTarjetas.Children.Contains(tarjeta));
            if (colActual is null) return;

            int idx = _columnas.IndexOf(colActual);
            if (idx >= 0 && idx < _columnas.Count - 1)
            {
                ColocarTarjetaEnColumna(tarjeta, _columnas[idx + 1]);
            }
        }

        private void Tarjeta_RetrocederSolicitado(object sender, RoutedEventArgs e)
        {
            if (e.OriginalSource is not TarjetaTarea tarjeta) return;

            var colActual = _columnas.FirstOrDefault(c => c.PanelTarjetas.Children.Contains(tarjeta));
            if (colActual is null) return;

            int idx = _columnas.IndexOf(colActual);
            if (idx > 0)
            {
                ColocarTarjetaEnColumna(tarjeta, _columnas[idx - 1]);
            }
        }

        private void Tarjeta_EliminarSolicitado(object sender, RoutedEventArgs e)
        {
            if (e.OriginalSource is not TarjetaTarea tarjeta) return;

            DesuscribirYEliminar(tarjeta);
            RefrescarAparienciaTarjetas();
            TableroModificado?.Invoke(this, EventArgs.Empty);
        }

        private void BtnEditarColumna_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is ColumnaTablero col)
            {
                SolicitarEditarColumna?.Invoke(this, col);
            }
        }

        private void BtnEliminarColumna_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is ColumnaTablero col)
            {
                if (_columnas.Count <= 1)
                {
                    MessageBox.Show("Debe quedar al menos una columna en el tablero.", "Aviso",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                var res = MessageBox.Show(
                    $"¿Eliminar la columna \"{col.Nombre}\"? Sus tarjetas pasarán a una columna vecina.",
                    "Confirmar eliminación",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (res == MessageBoxResult.Yes)
                {
                    EliminarColumna(col);
                }
            }
        }

        private void Columna_DragOver(object sender, DragEventArgs e)
        {
            e.Effects = e.Data.GetDataPresent(typeof(TarjetaTarea))
                ? DragDropEffects.Move
                : DragDropEffects.None;
            e.Handled = true;
        }

        private void Columna_Drop(object sender, DragEventArgs e)
        {
            if (sender is FrameworkElement fe &&
                fe.Tag is ColumnaTablero columnaDestino &&
                e.Data.GetData(typeof(TarjetaTarea)) is TarjetaTarea tarjeta)
            {
                ColocarTarjetaEnColumna(tarjeta, columnaDestino);
            }
        }

        public IReadOnlyList<TareaDto> ObtenerTareas()
        {
            return ObtenerTodasLasTarjetas()
                .Select(t => new TareaDto(t.Titulo, t.Descripcion, t.Estado, t.Prioridad, t.FechaCreacion))
                .ToList();
        }

        public void GuardarEnJson(string rutaArchivo)
        {
            var estado = new EstadoTableroDto(
                _columnas.Select(c => new ColumnaDto(c.Nombre, c.ColorHex)).ToList(),
                ObtenerTareas().ToList());

            var opciones = new JsonSerializerOptions { WriteIndented = true };
            File.WriteAllText(rutaArchivo, JsonSerializer.Serialize(estado, opciones));
        }

        public void CargarDesdeJson(string rutaArchivo)
        {
            if (!File.Exists(rutaArchivo)) return;

            string json = File.ReadAllText(rutaArchivo);
            var estado = JsonSerializer.Deserialize<EstadoTableroDto>(json);
            if (estado is null) return;

            foreach (var t in ObtenerTodasLasTarjetas().ToList())
                DesuscribirYEliminar(t);

            _columnas.Clear();
            if (estado.Columnas is { Count: > 0 })
            {
                foreach (var col in estado.Columnas)
                {
                    AgregarColumna(col.Nombre, col.ColorHex);
                }
            }
            else
            {
                InicializarColumnasPorDefecto();
            }

            if (estado.Tareas is not null)
            {
                foreach (var item in estado.Tareas)
                {
                    AgregarTarea(item.Titulo, item.Descripcion, item.Estado, item.Prioridad, item.FechaCreacion);
                }
            }

            RefrescarAparienciaTarjetas();
        }
    }
}