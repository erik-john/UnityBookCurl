using System;

namespace BookCurlSample
{
    /// <summary>
    /// Analytic, cylindrical paper-curl model in normalized page coordinates.
    /// U runs outward from the binding (0..1); V runs top to bottom (0..height).
    /// No Unity dependencies: the geometry can be validated independently.
    /// </summary>
    public static class CurlGeometry
    {
        public struct Parameters
        {
            public readonly bool IsFlat;
            public readonly double Nx, Ny, Radius, Fold;
            public Parameters(bool flat, double nx, double ny, double radius, double fold)
            {
                IsFlat = flat; Nx = nx; Ny = ny; Radius = radius; Fold = fold;
            }
        }

        public struct Vertex
        {
            public readonly double U, V, Lift;
            public Vertex(double u, double v, double lift) { U = u; V = v; Lift = lift; }
        }

        public static double Clamp(double value, double min, double max)
        {
            return Math.Max(min, Math.Min(value, max));
        }

        /// <summary>
        /// Computes a fold that can approach, but cannot intersect, the binding.
        /// Clamping the pointer longitudinally prevents an outward/downward drag
        /// from rotating an entire page off the spine.
        /// </summary>
        public static Parameters Calculate(double height, double cornerV, double targetU, double targetV)
        {
            height = Math.Max(0.01, height);
            cornerV = cornerV <= height * 0.5 ? 0.0 : height;
            double dx = Clamp(1.0 - targetU, 0.0, 2.0);
            if (dx < 0.0001) return new Parameters(true, 1.0, 0.0, 0.0, 1.0);
            double dy = Clamp(cornerV - Clamp(targetV, 0.0, height), -dx * 1.25, dx * 1.25);
            double distance = Math.Sqrt(dx * dx + dy * dy);
            double nx = dx / distance, ny = dy / distance;
            double radius = Math.Min(0.135, distance * 0.145)
                * Math.Max(0.004, 1.0 - Clamp((dx - 1.35) / 0.65, 0.0, 1.0));
            radius = Math.Max(0.0005, radius);
            double cornerProjection = nx + ny * cornerV;
            // At U=0, Nx*U+Ny*V reaches its maximum at one of the two ends.
            // Keeping Fold >= this maximum pins the WHOLE edge, not just a corner.
            double spineProjection = Math.Max(0.0, ny * height);
            double fold = Math.Max(spineProjection, cornerProjection - (distance + Math.PI * radius) * 0.5);
            return new Parameters(false, nx, ny, radius, fold);
        }

        public static Vertex Deform(double u, double v, Parameters p)
        {
            // Explicit invariant: even at extreme drag targets the spine cannot move.
            if (p.IsFlat || u == 0.0) return new Vertex(u, v, 0.0);
            double s = p.Nx * u + p.Ny * v - p.Fold;
            if (s <= 0.0) return new Vertex(u, v, 0.0);
            double mapped, lift;
            if (s < Math.PI * p.Radius)
            {
                double theta = s / p.Radius;
                mapped = p.Radius * Math.Sin(theta);
                lift = p.Radius * (1.0 - Math.Cos(theta));
            }
            else
            {
                mapped = -(s - Math.PI * p.Radius);
                lift = 2.0 * p.Radius;
            }
            double delta = mapped - s;
            return new Vertex(u + p.Nx * delta, v + p.Ny * delta, lift);
        }
    }
}
