using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace BrowserPicker
{
    /// <summary>Just enough read-only SQLite, using the copy that is built into Windows 10 and 11.</summary>
    internal static class Sqlite
    {
        private const string Dll = "winsqlite3.dll";
        private const int OpenReadOnly = 1, Ok = 0, Row = 100;

        /// <summary>Returns the rows as text, or no rows when the database cannot be read.</summary>
        public static List<string[]> Query(string file, string sql)
        {
            var rows = new List<string[]>();
            IntPtr db = IntPtr.Zero, statement = IntPtr.Zero;
            try
            {
                if (sqlite3_open_v2(file, out db, OpenReadOnly, IntPtr.Zero) != Ok) return rows;
                sqlite3_busy_timeout(db, 200);
                if (sqlite3_prepare_v2(db, sql, -1, out statement, IntPtr.Zero) != Ok) return rows;

                while (sqlite3_step(statement) == Row)
                {
                    var row = new string[sqlite3_column_count(statement)];
                    for (int i = 0; i < row.Length; i++) row[i] = ColumnText(statement, i);
                    rows.Add(row);
                }
                return rows;
            }
            finally
            {
                sqlite3_finalize(statement);
                sqlite3_close(db);
            }
        }

        private static string ColumnText(IntPtr statement, int column)
        {
            IntPtr text = sqlite3_column_text(statement, column);
            if (text == IntPtr.Zero) return "";
            var bytes = new byte[sqlite3_column_bytes(statement, column)];
            Marshal.Copy(text, bytes, 0, bytes.Length);
            return Encoding.UTF8.GetString(bytes);
        }

        [DllImport(Dll)] private static extern int sqlite3_open_v2([MarshalAs(UnmanagedType.LPUTF8Str)] string file, out IntPtr db, int flags, IntPtr vfs);
        [DllImport(Dll)] private static extern int sqlite3_busy_timeout(IntPtr db, int milliseconds);
        [DllImport(Dll)] private static extern int sqlite3_prepare_v2(IntPtr db, [MarshalAs(UnmanagedType.LPUTF8Str)] string sql, int length, out IntPtr statement, IntPtr tail);
        [DllImport(Dll)] private static extern int sqlite3_step(IntPtr statement);
        [DllImport(Dll)] private static extern int sqlite3_column_count(IntPtr statement);
        [DllImport(Dll)] private static extern IntPtr sqlite3_column_text(IntPtr statement, int column);
        [DllImport(Dll)] private static extern int sqlite3_column_bytes(IntPtr statement, int column);
        [DllImport(Dll)] private static extern int sqlite3_finalize(IntPtr statement);
        [DllImport(Dll)] private static extern int sqlite3_close(IntPtr db);
    }
}
