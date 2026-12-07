// What can be looked at in the dock explore mode: each entry finds its model in the scene by name and carries the
// short text of its info card. Built once per visit to the mode, so bought gear and story boats are up to date.
using System.Collections.Generic;
using UnityEngine;

namespace DermagaLestari
{
    public enum ExhibitAction { None, Sail, Market, Shop, Sleep, Book }

    public sealed class Exhibit
    {
        public string title, icon, text, tip, actionLabel;
        public ExhibitAction action;
        public float yawOffset;          // degrees away from the model's front (+Z)
        public float fixedYaw = float.NaN;
        public float pitch = 15f, zoom = 1f;
        public bool isPerson;            // turns to the camera when looked at
        public bool keepGlow;            // small things stay lit so they can be told apart
        public Transform lineEnd;        // thin things (the rod) are picked along the line root -> lineEnd

        public Transform root;
        public readonly List<Renderer> meshes = new List<Renderer>(); // plain and skinned (the people)
        public Bounds pickBox;           // local to root; zero size = pick by the meshes
        public readonly List<Exhibit> parts = new List<Exhibit>();
        public Exhibit owner;            // set on boat parts

        public bool Alive => root != null && root.gameObject.activeInHierarchy;

        public float CameraYaw => float.IsNaN(fixedYaw) ? root.eulerAngles.y + 180f + yawOffset : fixedYaw;

        /// <summary>Mesh a renderer draws (a skinned one in its rest pose), null for anything else.</summary>
        public static Mesh MeshOf(Renderer r)
        {
            if (r is SkinnedMeshRenderer skin) return skin.sharedMesh;
            return r is MeshRenderer && r.TryGetComponent(out MeshFilter mf) ? mf.sharedMesh : null;
        }

        public Bounds WorldBounds()
        {
            bool any = false;
            var b = new Bounds(root.position, Vector3.one);
            if (pickBox.size.sqrMagnitude > 0f) return Transformed(pickBox, root.localToWorldMatrix);
            for (int i = 0; i < meshes.Count; i++)
            {
                var r = meshes[i];
                if (r == null || !r.gameObject.activeInHierarchy) continue;
                var w = Transformed(MeshOf(r).bounds, r.transform.localToWorldMatrix);
                if (!any) { b = w; any = true; } else b.Encapsulate(w);
            }
            return b;
        }

        static Bounds Transformed(Bounds local, Matrix4x4 m)
        {
            var c = m.MultiplyPoint3x4(local.center);
            var e = local.extents;
            var ax = m.MultiplyVector(new Vector3(e.x, 0f, 0f));
            var ay = m.MultiplyVector(new Vector3(0f, e.y, 0f));
            var az = m.MultiplyVector(new Vector3(0f, 0f, e.z));
            var ext = new Vector3(Mathf.Abs(ax.x) + Mathf.Abs(ay.x) + Mathf.Abs(az.x),
                Mathf.Abs(ax.y) + Mathf.Abs(ay.y) + Mathf.Abs(az.y),
                Mathf.Abs(ax.z) + Mathf.Abs(ay.z) + Mathf.Abs(az.z));
            return new Bounds(c, ext * 2f);
        }

        /// <summary>World distance along the ray to this model's box(es), or float.MaxValue when it misses. No allocations.</summary>
        public float Raycast(Ray ray)
        {
            if (pickBox.size.sqrMagnitude > 0f) return RayBox(ray, root, pickBox);
            if (lineEnd != null) return RaySegment(ray, root.position, lineEnd.position, 0.14f);
            float best = float.MaxValue;
            for (int i = 0; i < meshes.Count; i++)
            {
                var r = meshes[i];
                if (r == null || !r.gameObject.activeInHierarchy) continue;
                best = Mathf.Min(best, RayBox(ray, r.transform, MeshOf(r).bounds));
            }
            return best;
        }

        static float RaySegment(Ray ray, Vector3 a, Vector3 b, float radius)
        {
            for (int i = 0; i <= 16; i++) // a handful of beads along the segment is enough for picking
            {
                var p = Vector3.Lerp(a, b, i / 16f);
                float along = Vector3.Dot(p - ray.origin, ray.direction);
                if (along > 0f && (ray.GetPoint(along) - p).sqrMagnitude <= radius * radius) return along;
            }
            return float.MaxValue;
        }

        static float RayBox(Ray ray, Transform t, Bounds local)
        {
            var o = t.InverseTransformPoint(ray.origin);
            var d = t.InverseTransformPoint(ray.origin + ray.direction) - o;
            var local1 = new Ray(o, d);
            if (!local.IntersectRay(local1, out float dist)) return float.MaxValue;
            var hit = t.TransformPoint(local1.GetPoint(Mathf.Max(dist, 0f)));
            return Vector3.Distance(ray.origin, hit);
        }
    }

    public static class DockExhibits
    {
        /// <summary>All models that are in the scene right now, in the order the tour shows them.</summary>
        public static List<Exhibit> Build()
        {
            var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude);
            var list = new List<Exhibit>();

            Transform Find(string name)
            {
                foreach (var t in all) if (t.name == name) return t;
                return null;
            }
            Exhibit Add(Transform root, string title, string icon, string text, string tip = "")
            {
                if (root == null) return null;
                var e = new Exhibit { root = root, title = title, icon = icon, text = text, tip = tip };
                Collect(root, e.meshes);
                if (e.meshes.Count == 0) return null;
                list.Add(e);
                return e;
            }
            void Act(Exhibit e, ExhibitAction a, string label) { if (e != null) { e.action = a; e.actionLabel = label; } }

            var boat = Add(Find("KM_HARAPAN_II"), "KM Harapan II", "ico_sail",
                "Jukung bercadik milik Raka. Dua cadik di sisi lambung membuatnya tetap stabil saat dihantam ombak.",
                "Pilih alat di geladak untuk melihatnya dari dekat.");
            Act(boat, ExhibitAction.Sail, "Melaut");
            if (boat != null)
            {
                boat.yawOffset = -35f; boat.pitch = 18f; boat.zoom = 0.74f;
                Part(boat, "Boat_RodBasic", "Joran", "ico_rod", "Batang lentur yang meredam sentakan ikan supaya senar tidak putus.");
                Part(boat, "Boat_RodPro", "Joran", "ico_rod", "Batang lentur yang meredam sentakan ikan supaya senar tidak putus.");
                Part(boat, "Boat_HandlineSpool", "Pancing ulur", "ico_hook", "Gulungan senar tanpa joran. Gigitan ikan dirasakan langsung lewat jari.");
                Part(boat, "Boat_Serok", "Serok", "ico_net", "Jaring bertangkai untuk mengangkat ikan dari air tanpa melukainya.");
                Part(boat, "Boat_Ganco", "Ganco", "ico_anchor", "Pengait bertangkai untuk menaikkan ikan besar. Tidak dipakai pada ikan yang akan dilepas.");
                Part(boat, "Boat_LifeJacket", "Rompi", "ico_shield", "Pelampung badan, penyelamat bila jatuh ke laut.");
                Part(boat, "Boat_NavLight", "Lampu navigasi", "ico_star", "Lampu agar kapal lain melihat perahu ini pada malam hari.");
            }

            var tpi = Add(Find("Bldg_TPI"), "TPI Lestari", "ico_anchor",
                "Tempat Pelelangan Ikan. Tangkapan dibawa ke sini untuk ditimbang, dicatat, dan dijual secara resmi.",
                "Hanya ikan legal yang dibeli: cukup ukuran dan tidak dilindungi.");
            Act(tpi, ExhibitAction.Market, "Buka TPI");
            if (tpi != null) { tpi.yawOffset = -16f; tpi.zoom = 0.82f; }

            var shop = Add(Find("Bldg_Shop"), "Toko Pancing", "ico_shop",
                "Warung berkanopi merah putih: joran, pancing ulur, umpan, bubu lipat, dan perlengkapan kapal.");
            Act(shop, ExhibitAction.Shop, "Buka toko");
            if (shop != null) { shop.yawOffset = 20f; shop.zoom = 0.9f; }

            var inn = Add(Find("Bldg_Inn"), "Penginapan", "ico_inn",
                "Rumah panggung dari kayu. Lantainya ditinggikan supaya tetap kering saat air pasang.");
            Act(inn, ExhibitAction.Sleep, "Istirahat");
            if (inn != null) { inn.yawOffset = 18f; inn.zoom = 0.85f; }

            var fuel = Add(Find("Bldg_FuelStation"), "SPBUN", "ico_fuel",
                "Stasiun solar untuk nelayan: tangki, drum, dan dua pompa. Tanpa solar jukung tidak bisa melaut.");
            Act(fuel, ExhibitAction.Shop, "Isi BBM");
            if (fuel != null) { fuel.yawOffset = -20f; fuel.zoom = 0.95f; }

            var board = Add(Find("Prop_NoticeBoard_KKP"), "Papan KKP", "ico_book",
                "Papan pengumuman Kementerian Kelautan dan Perikanan: ukuran tangkap minimal dan satwa yang dilindungi.");
            Act(board, ExhibitAction.Book, "Baca Buku Saku");
            if (board != null) { board.yawOffset = 14f; board.pitch = 8f; }

            var bubu = Add(Find("Display_BubuLipat"), "Bubu lipat", "ico_bubu",
                "Perangkap yang bisa dilipat dan ditinggal merendam. Ikan kecil masih bisa keluar lewat celah pelolosan.",
                "Pasang di dasar pasir, jangan di atas karang.");
            Act(bubu, ExhibitAction.Shop, "Lihat di toko");
            if (bubu != null) { bubu.yawOffset = 25f; bubu.pitch = 32f; bubu.zoom = 1.15f; }

            var table = Add(Find("Village_SortingTable"), "Meja sortir", "ico_ruler",
                "Meja dengan penggaris kayu. Ikan diukur di sini sebelum diputuskan: disimpan atau dilepas.");
            if (table != null) { table.pitch = 38f; table.zoom = 1.2f; }

            Transform rack = null;
            foreach (var t in all) // the rack nearest to the pier
                if (t.name == "DryingRack" && (rack == null || t.position.sqrMagnitude < rack.position.sqrMagnitude)) rack = t;
            var dry = Add(rack, "Jemuran ikan asin", "ico_fish",
                "Ikan digarami lalu dijemur di para-para bambu supaya tahan lama tanpa pendingin.");
            if (dry != null) { dry.fixedYaw = 160f; dry.pitch = 30f; }

            var canoe = Add(Find("Boat_PerahuPancing_Beached"), "Perahu pancing", "ico_hook",
                "Perahu bercadik yang ditarik ke pasir. Memancing satu per satu memudahkan nelayan memilih ikan.");
            if (canoe != null) { canoe.yawOffset = 55f; canoe.pitch = 22f; canoe.zoom = 0.9f; }

            var netBoat = Add(Find("Boat_PerahuJaring_Beached"), "Perahu jaring", "ico_net",
                "Perahu dengan tumpukan jaring dan pelampung. Besar mata jaring menentukan ikan kecil bisa lolos atau tidak.");
            if (netBoat != null) { netBoat.yawOffset = -55f; netBoat.pitch = 24f; netBoat.zoom = 0.9f; }

            var bin = Add(Find("Prop_TrashBin"), "Tempat sampah pilah", "ico_trash",
                "Plastik dipisahkan di darat supaya tidak berakhir di laut dan termakan penyu.");
            if (bin != null) { bin.fixedYaw = 215f; bin.pitch = 24f; bin.zoom = 1.2f; }

            var school = Add(Find("School_Kembung"), "Ikan di bawah dermaga", "ico_fish",
                "Gerombolan kembung berenang di dekat tiang dermaga. Airnya jernih sampai terlihat dari atas.");
            if (school != null)
            {
                school.pickBox = new Bounds(Vector3.zero, new Vector3(7f, 1.2f, 5f));
                school.fixedYaw = 100f; school.pitch = 68f; school.zoom = 0.44f; school.keepGlow = true;
            }

            Person(Add(Find("NPC_PakSabar"), "Pak Haji Sabar", "ico_help",
                "Nelayan senior berpeci putih. Dia yang mengajari Raka memakai tiap alat tangkap."), 190f);
            Person(Add(Find("NPC_MbakSari"), "Mbak Sari", "ico_shop",
                "Pengelola TPI, toko pancing, dan SPBUN di dermaga ini."), 160f);
            Person(Add(Find("NPC_Larasati"), "Inspektur Larasati", "ico_shield",
                "Petugas PSDKP yang mengawasi agar laut dipakai sesuai aturan."), 235f);
            Person(Add(Find("NPC_Darma"), "Juragan Darma", "ico_warn",
                "Tengkulak dari Dermaga Tikus. Tawarannya manis, utangnya mencekik."), 125f);

            var darmaBoat = Add(Find("Boat_Penadah_Darma"), "Perahu penadah", "ico_warn",
                "Perahu gelap milik Juragan Darma yang menampung tangkapan tanpa surat.");
            if (darmaBoat != null) { darmaBoat.fixedYaw = 125f; darmaBoat.pitch = 26f; darmaBoat.zoom = 0.9f; }

            var traffic = Find("FishermenTraffic");
            if (traffic != null)
                foreach (Transform t in traffic)
                {
                    if (!t.gameObject.activeInHierarchy) continue;
                    var other = Add(t, "Nelayan lain", "ico_compass",
                        "Perahu nelayan lain di pelabuhan. Lautnya dipakai bersama, jadi ikannya juga milik bersama.");
                    if (other != null) { other.yawOffset = 50f; other.pitch = 20f; other.zoom = 0.75f; }
                }
            return list;
        }

        static void Person(Exhibit e, float yaw)
        {
            if (e == null) return;
            e.isPerson = true; e.fixedYaw = yaw; e.pitch = 8f; e.zoom = 1.05f;
        }

        static void Part(Exhibit owner, string suffix, string title, string icon, string text)
        {
            foreach (var mf in owner.meshes)
            {
                if (mf == null || !mf.name.EndsWith(suffix) || !mf.gameObject.activeInHierarchy) continue;
                var p = new Exhibit { root = mf.transform, title = title, icon = icon, text = text, owner = owner,
                    yawOffset = owner.yawOffset - 20f, pitch = 60f, zoom = 1.45f, keepGlow = true };
                if (suffix.StartsWith("Boat_Rod"))
                {
                    p.pitch = 24f; p.zoom = 0.68f;
                    foreach (var t in owner.root.GetComponentsInChildren<Transform>(true))
                        if (t.name.EndsWith("Boat_RodTip")) p.lineEnd = t;
                }
                p.meshes.Add(mf);
                owner.parts.Add(p);
                return;
            }
        }

        public static void Collect(Transform root, List<Renderer> into)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(false))
                if (Exhibit.MeshOf(r) != null) into.Add(r);
        }
    }
}
