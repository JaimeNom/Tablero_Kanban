using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Componentes.Tareas
{
    public enum PrioridadTarea
    {
        Baja,
        Media,
        Alta
    }

    public partial class TarjetaTarea : UserControl
    {
        private Point _puntoInicioArrastre;
        private bool _arrastrando;

        public TarjetaTarea()
        {
            InitializeComponent();
            ActualizarEstiloPrioridad(Prioridad);
        }

        public static readonly DependencyProperty TituloProperty =
            DependencyProperty.Register(
                nameof(Titulo),
                typeof(string),
                typeof(TarjetaTarea),
                new PropertyMetadata(string.Empty));

        [Category("Datos de Tarea")]
        [Description("Título principal de la tarea.")]
        public string Titulo
        {
            get => (string)GetValue(TituloProperty);
            set => SetValue(TituloProperty, value);
        }

        public static readonly DependencyProperty DescripcionProperty =
            DependencyProperty.Register(
                nameof(Descripcion),
                typeof(string),
                typeof(TarjetaTarea),
                new PropertyMetadata(string.Empty));

        [Category("Datos de Tarea")]
        [Description("Descripción detallada de la tarea.")]
        public string Descripcion
        {
            get => (string)GetValue(DescripcionProperty);
            set => SetValue(DescripcionProperty, value);
        }

        public static readonly DependencyProperty EstadoProperty =
            DependencyProperty.Register(
                nameof(Estado),
                typeof(string),
                typeof(TarjetaTarea),
                new PropertyMetadata("Pendiente"));

        [Category("Datos de Tarea")]
        [Description("Nombre de la columna o estado actual de la tarea.")]
        public string Estado
        {
            get => (string)GetValue(EstadoProperty);
            set => SetValue(EstadoProperty, value);
        }

        public static readonly DependencyProperty PrioridadProperty =
            DependencyProperty.Register(
                nameof(Prioridad),
                typeof(PrioridadTarea),
                typeof(TarjetaTarea),
                new PropertyMetadata(PrioridadTarea.Media, OnPrioridadChanged));

        [Category("Datos de Tarea")]
        [Description("Nivel de prioridad visual de la tarea.")]
        public PrioridadTarea Prioridad
        {
            get => (PrioridadTarea)GetValue(PrioridadProperty);
            set => SetValue(PrioridadProperty, value);
        }

        private static void OnPrioridadChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is TarjetaTarea tarjeta && e.NewValue is PrioridadTarea nuevaPrioridad)
            {
                tarjeta.ActualizarEstiloPrioridad(nuevaPrioridad);
            }
        }

        public static readonly DependencyProperty FechaCreacionProperty =
            DependencyProperty.Register(
                nameof(FechaCreacion),
                typeof(DateTime),
                typeof(TarjetaTarea),
                new PropertyMetadata(DateTime.Now));

        [Category("Datos de Tarea")]
        [Description("Fecha y hora en la que se creó la tarea.")]
        public DateTime FechaCreacion
        {
            get => (DateTime)GetValue(FechaCreacionProperty);
            set => SetValue(FechaCreacionProperty, value);
        }

        public void AplicarColorColumna(string colorHex, bool puedeRetroceder, bool puedeAvanzar)
        {
            if (BarraEstado is not null)
            {
                try
                {
                    BarraEstado.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(colorHex));
                }
                catch
                {
                    BarraEstado.Background = Brushes.SlateGray;
                }
            }

            if (BtnRetroceder is not null)
                BtnRetroceder.Visibility = puedeRetroceder ? Visibility.Visible : Visibility.Collapsed;

            if (BtnAvanzar is not null)
                BtnAvanzar.Visibility = puedeAvanzar ? Visibility.Visible : Visibility.Collapsed;
        }

        private void ActualizarEstiloPrioridad(PrioridadTarea prioridad)
        {
            if (BadgePrioridad is null || TxtBadgePrioridad is null) return;

            switch (prioridad)
            {
                case PrioridadTarea.Alta:
                    BadgePrioridad.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FEE2E2"));
                    TxtBadgePrioridad.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#B91C1C"));
                    break;
                case PrioridadTarea.Media:
                    BadgePrioridad.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FEF3C7"));
                    TxtBadgePrioridad.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#B45309"));
                    break;
                case PrioridadTarea.Baja:
                    BadgePrioridad.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#DCFCE7"));
                    TxtBadgePrioridad.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#15803D"));
                    break;
            }
        }

        public static readonly RoutedEvent AvanzarSolicitadoEvent =
            EventManager.RegisterRoutedEvent(
                nameof(AvanzarSolicitado),
                RoutingStrategy.Bubble,
                typeof(RoutedEventHandler),
                typeof(TarjetaTarea));

        [Category("Acciones de Tarea")]
        [Description("Se dispara al solicitar mover la tarea a la siguiente columna.")]
        public event RoutedEventHandler AvanzarSolicitado
        {
            add => AddHandler(AvanzarSolicitadoEvent, value);
            remove => RemoveHandler(AvanzarSolicitadoEvent, value);
        }

        protected virtual void OnAvanzarSolicitado()
        {
            RaiseEvent(new RoutedEventArgs(AvanzarSolicitadoEvent, this));
        }

        public static readonly RoutedEvent RetrocederSolicitadoEvent =
            EventManager.RegisterRoutedEvent(
                nameof(RetrocederSolicitado),
                RoutingStrategy.Bubble,
                typeof(RoutedEventHandler),
                typeof(TarjetaTarea));

        [Category("Acciones de Tarea")]
        [Description("Se dispara al solicitar mover la tarea a la columna anterior.")]
        public event RoutedEventHandler RetrocederSolicitado
        {
            add => AddHandler(RetrocederSolicitadoEvent, value);
            remove => RemoveHandler(RetrocederSolicitadoEvent, value);
        }

        protected virtual void OnRetrocederSolicitado()
        {
            RaiseEvent(new RoutedEventArgs(RetrocederSolicitadoEvent, this));
        }

        public static readonly RoutedEvent EliminarSolicitadoEvent =
            EventManager.RegisterRoutedEvent(
                nameof(EliminarSolicitado),
                RoutingStrategy.Bubble,
                typeof(RoutedEventHandler),
                typeof(TarjetaTarea));

        [Category("Acciones de Tarea")]
        [Description("Se dispara al solicitar eliminar la tarea del tablero.")]
        public event RoutedEventHandler EliminarSolicitado
        {
            add => AddHandler(EliminarSolicitadoEvent, value);
            remove => RemoveHandler(EliminarSolicitadoEvent, value);
        }

        protected virtual void OnEliminarSolicitado()
        {
            RaiseEvent(new RoutedEventArgs(EliminarSolicitadoEvent, this));
        }

        public static readonly RoutedEvent TareaSeleccionadaEvent =
            EventManager.RegisterRoutedEvent(
                nameof(TareaSeleccionada),
                RoutingStrategy.Bubble,
                typeof(RoutedEventHandler),
                typeof(TarjetaTarea));

        [Category("Acciones de Tarea")]
        [Description("Se dispara al hacer clic en la tarjeta para ver su información.")]
        public event RoutedEventHandler TareaSeleccionada
        {
            add => AddHandler(TareaSeleccionadaEvent, value);
            remove => RemoveHandler(TareaSeleccionadaEvent, value);
        }

        protected virtual void OnTareaSeleccionada()
        {
            RaiseEvent(new RoutedEventArgs(TareaSeleccionadaEvent, this));
        }

        private void BtnAvanzar_Click(object sender, RoutedEventArgs e)
        {
            e.Handled = true;
            OnAvanzarSolicitado();
        }

        private void BtnRetroceder_Click(object sender, RoutedEventArgs e)
        {
            e.Handled = true;
            OnRetrocederSolicitado();
        }

        private void BtnEliminar_Click(object sender, RoutedEventArgs e)
        {
            e.Handled = true;
            OnEliminarSolicitado();
        }

        protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnPreviewMouseLeftButtonDown(e);
            _puntoInicioArrastre = e.GetPosition(null);
            _arrastrando = false;
        }

        private void MarcoTarjeta_MouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed && !_arrastrando)
            {
                Vector diff = _puntoInicioArrastre - e.GetPosition(null);
                if (Math.Abs(diff.X) > SystemParameters.MinimumHorizontalDragDistance ||
                    Math.Abs(diff.Y) > SystemParameters.MinimumVerticalDragDistance)
                {
                    _arrastrando = true;
                    DragDrop.DoDragDrop(this, this, DragDropEffects.Move);
                    _arrastrando = false;
                }
            }
        }

        private void MarcoTarjeta_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!_arrastrando)
            {
                OnTareaSeleccionada();
            }
        }
    }
}