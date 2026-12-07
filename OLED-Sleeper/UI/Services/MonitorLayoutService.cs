using OLED_Sleeper.UI.Services.Interfaces;
using OLED_Sleeper.UI.ViewModels;
using Serilog;
using System.Windows;

namespace OLED_Sleeper.UI.Services
{
    /// <summary>
    /// Scales real monitor bounds into positions in the layout view.
    /// </summary>
    public class MonitorLayoutService : IMonitorLayoutService
    {
        /// <inheritdoc />
        public void ArrangeMonitors(IReadOnlyList<MonitorLayoutViewModel> monitors, double containerWidth, double containerHeight)
        {
            if (!monitors.Any()) return;

            Log.Debug("--- Starting Layout Calculation ---");
            Log.Debug("Container size: {Width}x{Height}", containerWidth, containerHeight);

            var totalBounds = CalculateTotalBounds(monitors);
            Log.Debug("Calculated TotalBounds: {Bounds}", totalBounds);

            var (scale, offsetX, offsetY) = CalculateLayoutParameters(containerWidth, containerHeight, totalBounds);

            foreach (var monitor in monitors)
            {
                var scaledBounds = ScaleBounds(monitor.Bounds, totalBounds, scale, offsetX, offsetY);
                monitor.Arrange(scaledBounds);
                Log.Debug("Arranged {DeviceName}: Bounds={Bounds}, ScaledBounds={ScaledBounds}",
                    monitor.DeviceName, monitor.Bounds, scaledBounds);
            }

            Log.Debug("--- Finished Layout Calculation ---");
        }

        /// <summary>
        /// Converts a monitor's screen bounds into its position and size in the layout view.
        /// </summary>
        /// <param name="bounds">The bounds of the monitor in screen coordinates.</param>
        /// <param name="totalBounds">The total bounds of all monitors.</param>
        /// <param name="scale">The scale factor for layout display.</param>
        /// <param name="offsetX">The X offset for layout positioning.</param>
        /// <param name="offsetY">The Y offset for layout positioning.</param>
        /// <returns>The monitor's position and size in the layout view.</returns>
        private static Rect ScaleBounds(Rect bounds, Rect totalBounds, double scale, double offsetX, double offsetY)
        {
            return new Rect(
                (bounds.Left - totalBounds.Left) * scale + offsetX,
                (bounds.Top - totalBounds.Top) * scale + offsetY,
                bounds.Width * scale,
                bounds.Height * scale
            );
        }

        /// <summary>
        /// Calculates the scale and offsets for the layout.
        /// </summary>
        /// <param name="containerWidth">The width of the container.</param>
        /// <param name="containerHeight">The height of the container.</param>
        /// <param name="totalBounds">The total bounds of all monitors.</param>
        /// <returns>A tuple containing scale, offsetX, and offsetY.</returns>
        private static (double scale, double offsetX, double offsetY) CalculateLayoutParameters(double containerWidth, double containerHeight, Rect totalBounds)
        {
            double scale = CalculateScale(containerWidth, containerHeight, totalBounds);
            Log.Debug("Calculated Scale factor: {Scale}", scale);
            double scaledLayoutWidth = totalBounds.Width * scale;
            double scaledLayoutHeight = totalBounds.Height * scale;
            double offsetX = (containerWidth - scaledLayoutWidth) / 2;
            double offsetY = (containerHeight - scaledLayoutHeight) / 2;
            Log.Debug("Calculated Offset: X={OffsetX}, Y={OffsetY}", offsetX, offsetY);
            return (scale, offsetX, offsetY);
        }

        /// <summary>
        /// Calculates the total bounding rectangle that contains all monitors.
        /// </summary>
        /// <param name="monitors">The monitors to enclose.</param>
        /// <returns>The total bounding rectangle.</returns>
        private static Rect CalculateTotalBounds(IReadOnlyList<MonitorLayoutViewModel> monitors)
        {
            return new Rect(
                monitors.Min(m => m.Bounds.Left),
                monitors.Min(m => m.Bounds.Top),
                monitors.Max(m => m.Bounds.Right) - monitors.Min(m => m.Bounds.Left),
                monitors.Max(m => m.Bounds.Bottom) - monitors.Min(m => m.Bounds.Top)
            );
        }

        /// <summary>
        /// Calculates the scale factor to fit all monitors within the container.
        /// </summary>
        /// <param name="containerWidth">The width of the container.</param>
        /// <param name="containerHeight">The height of the container.</param>
        /// <param name="totalBounds">The total bounds of all monitors.</param>
        /// <returns>The scale factor.</returns>
        private static double CalculateScale(double containerWidth, double containerHeight, Rect totalBounds)
        {
            return Math.Min(containerWidth / totalBounds.Width, containerHeight / totalBounds.Height) * 0.9;
        }
    }
}