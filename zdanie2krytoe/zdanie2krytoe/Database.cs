using System;
using System.Data;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace zdanie2krytoe
{
    // В Windows 10 и 11 уже есть библиотека SQLite.
    class Database
    {
        const string Library = "winsqlite3.dll";
        [DllImport(Library, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)] static extern int sqlite3_open16(string path, out IntPtr db);
        [DllImport(Library, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_close(IntPtr db);
        [DllImport(Library, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_exec(IntPtr db, byte[] sql, IntPtr callback, IntPtr arg, IntPtr error);
        [DllImport(Library, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)] static extern int sqlite3_prepare16_v2(IntPtr db, string sql, int size, out IntPtr stmt, IntPtr tail);
        [DllImport(Library, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)] static extern int sqlite3_bind_text16(IntPtr stmt, int index, string value, int size, IntPtr copy);
        [DllImport(Library, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_step(IntPtr stmt);
        [DllImport(Library, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_finalize(IntPtr stmt);
        [DllImport(Library, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_column_count(IntPtr stmt);
        [DllImport(Library, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)] static extern IntPtr sqlite3_column_name16(IntPtr stmt, int index);
        [DllImport(Library, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)] static extern IntPtr sqlite3_column_text16(IntPtr stmt, int index);
        [DllImport(Library, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)] static extern IntPtr sqlite3_errmsg16(IntPtr db);

        IntPtr db;

        public Database(string path)
        {
            Check(sqlite3_open16(path, out db));
            string sql = File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Base.sql"));
            sql = "PRAGMA busy_timeout=5000; PRAGMA foreign_keys=ON; BEGIN IMMEDIATE;\n" + sql + "\nCOMMIT;";
            Check(sqlite3_exec(db, Encoding.UTF8.GetBytes(sql + "\0"), IntPtr.Zero, IntPtr.Zero, IntPtr.Zero));
        }

        void Check(int code)
        {
            if (code != 0)
                throw new Exception(Marshal.PtrToStringUni(sqlite3_errmsg16(db)));
        }

        // Знаки вопроса в запросе заменяются параметрами.
        public DataTable Query(string sql, params string[] values)
        {
            IntPtr stmt;
            Check(sqlite3_prepare16_v2(db, sql, -1, out stmt, IntPtr.Zero));
            try
            {
                for (int i = 0; i < values.Length; i++)
                    Check(sqlite3_bind_text16(stmt, i + 1, values[i], -1, new IntPtr(-1)));

                DataTable table = new DataTable();
                for (int i = 0; i < sqlite3_column_count(stmt); i++)
                    table.Columns.Add(Marshal.PtrToStringUni(sqlite3_column_name16(stmt, i)));

                int code = sqlite3_step(stmt);
                while (code == 100) // Есть строка результата
                {
                    DataRow row = table.NewRow();
                    for (int i = 0; i < table.Columns.Count; i++)
                        row[i] = Marshal.PtrToStringUni(sqlite3_column_text16(stmt, i));
                    table.Rows.Add(row);
                    code = sqlite3_step(stmt);
                }
                if (code != 101) Check(code);
                return table;
            }
            finally { sqlite3_finalize(stmt); }
        }

        public void Close()
        {
            sqlite3_close(db);
        }
    }
}
