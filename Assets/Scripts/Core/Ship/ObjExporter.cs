using System;
using System.Globalization;
using System.Text;
using ToTheStars.Core.Terrain;

namespace ToTheStars.Core.Ship
{
    /// <summary>
    /// Zapis siatki do formatu Wavefront OBJ (do edycji np. w Blenderze).
    /// Unity używa układu lewoskrętnego, OBJ — prawoskrętnego: oś x jest odwracana, a kolejność wierzchołków
    /// w trójkącie zmieniana, żeby ściany dalej były zwrócone na zewnątrz. Każda część = osobny materiał (usemtl).
    /// </summary>
    public static class ObjExporter
    {
        public static string Export(string objectName, MeshData[] parts, string[] materialNames)
        {
            if (parts == null) throw new ArgumentNullException(nameof(parts));
            if (materialNames == null || materialNames.Length != parts.Length)
                throw new ArgumentException("one material name per part is required");

            var sb = new StringBuilder();
            sb.Append("# To The Stars — exported ship model\n");
            sb.Append("o ").Append(objectName).Append('\n');

            foreach (var part in parts)
                foreach (var v in part.vertices)
                    sb.Append("v ").Append(F(-v.x)).Append(' ').Append(F(v.y)).Append(' ').Append(F(v.z)).Append('\n');

            foreach (var part in parts)
                foreach (var n in part.normals)
                    sb.Append("vn ").Append(F(-n.x)).Append(' ').Append(F(n.y)).Append(' ').Append(F(n.z)).Append('\n');

            int offset = 1; // OBJ indeksuje od 1
            for (int p = 0; p < parts.Length; p++)
            {
                sb.Append("usemtl ").Append(materialNames[p]).Append('\n');
                var t = parts[p].triangles;
                for (int i = 0; i < t.Length; i += 3)
                {
                    int a = t[i] + offset, b = t[i + 1] + offset, c = t[i + 2] + offset;
                    sb.Append("f ").Append(a).Append("//").Append(a)
                      .Append(' ').Append(c).Append("//").Append(c)
                      .Append(' ').Append(b).Append("//").Append(b).Append('\n');
                }
                offset += parts[p].vertices.Length;
            }
            return sb.ToString();
        }

        static string F(float value)
        {
            if (Math.Abs(value) < 5e-7f) value = 0f; // bez „-0”
            return value.ToString("0.######", CultureInfo.InvariantCulture);
        }
    }
}
