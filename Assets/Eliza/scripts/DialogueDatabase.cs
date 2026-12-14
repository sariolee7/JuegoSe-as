using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

/// <summary>Una fila del CSV.</summary>
public class DialogueRow
{
    public string sceneId, lineId, character, expression, text, type, optionId, reaction, feedback, next;
    public int correct = -1;   // -1 = vacío (decisión sin respuesta correcta), 0 = incorrecta, 1 = correcta
    public int index;          // posición entre las filas de flujo de su escena
    public List<DialogueRow> options = new List<DialogueRow>();   // solo en filas "pregunta"
}

public class DialogueScene
{
    public string id;
    public List<DialogueRow> rows = new List<DialogueRow>();                 // filas de flujo (sin "opcion")
    public Dictionary<string, int> byId = new Dictionary<string, int>();     // id_linea -> índice en rows
}

/// <summary>
/// Carga TODOS los CSV que estén en Assets/Resources/Dialogos/ (no hay texto dentro del código).
/// Acepta separador coma, punto y coma (Excel en español) o tabulador, comillas y saltos de línea dentro de celdas.
/// Columnas: id_escena, id_linea, personaje, expresion, texto, tipo, id_opcion, es_correcta, reaccion,
///           retroalimentacion, siguiente_linea  (el orden no importa; se leen por el nombre del encabezado).
/// </summary>
public static class DialogueDatabase
{
    static Dictionary<string, DialogueScene> scenes;

    public static void Reload() { scenes = null; }

    public static bool TryGetScene(string id, out DialogueScene scene)
    {
        EnsureLoaded();
        scene = null;
        return !string.IsNullOrEmpty(id) && scenes.TryGetValue(id.Trim(), out scene);
    }

    static void EnsureLoaded()
    {
        if (scenes != null) return;
        scenes = new Dictionary<string, DialogueScene>(StringComparer.OrdinalIgnoreCase);
        foreach (var ta in Resources.LoadAll<TextAsset>("Dialogos"))
            Parse(ta.text, ta.name);
    }

    /// <summary>minúsculas, sin tildes, solo letras/números/guion bajo. "Guía Sorda" -> "guia_sorda".</summary>
    public static string Slug(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        string n = s.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (char c in n)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            sb.Append(char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : '_');
        }
        return sb.ToString().Trim('_');
    }

    // ---------- Interpretación del CSV ----------
    static void Parse(string csv, string source)
    {
        var table = ParseCsv(csv);
        if (table.Count < 2) return;

        var col = new Dictionary<string, int>();
        for (int i = 0; i < table[0].Length; i++) col[Slug(table[0][i])] = i;

        if (!col.ContainsKey("id_escena") || !col.ContainsKey("tipo"))
        {
            Debug.LogError("DialogueDatabase: '" + source + "' necesita al menos las columnas id_escena y tipo.");
            return;
        }

        var lastQuestion = new Dictionary<string, DialogueRow>(StringComparer.OrdinalIgnoreCase);

        for (int r = 1; r < table.Count; r++)
        {
            var c = table[r];
            string sceneId = Cell(c, col, "id_escena");
            if (sceneId.Length == 0 || sceneId.StartsWith("#")) continue;   // fila vacía o comentario

            var row = new DialogueRow
            {
                sceneId = sceneId,
                lineId = Cell(c, col, "id_linea"),
                character = Cell(c, col, "personaje"),
                expression = Cell(c, col, "expresion"),
                text = Cell(c, col, "texto").Replace("\\n", "\n"),
                type = Slug(Cell(c, col, "tipo")),
                optionId = Cell(c, col, "id_opcion"),
                correct = ParseBool(Cell(c, col, "es_correcta")),
                reaction = Cell(c, col, "reaccion"),
                feedback = Cell(c, col, "retroalimentacion").Replace("\\n", "\n"),
                next = Cell(c, col, "siguiente_linea"),
            };
            if (row.type.Length == 0) row.type = "linea";

            if (!scenes.TryGetValue(sceneId, out var scene))
            {
                scene = new DialogueScene { id = sceneId };
                scenes[sceneId] = scene;
            }

            if (row.type == "opcion")
            {
                if (lastQuestion.TryGetValue(sceneId, out var q)) q.options.Add(row);
                else Debug.LogWarning("DialogueDatabase: opción sin pregunta previa en '" + sceneId + "' (id_linea " + row.lineId + ").");
            }
            else
            {
                row.index = scene.rows.Count;
                scene.rows.Add(row);
                if (row.lineId.Length > 0) scene.byId[row.lineId] = row.index;
                if (row.type == "pregunta") lastQuestion[sceneId] = row;
            }
        }
    }

    static string Cell(string[] cells, Dictionary<string, int> col, string name)
    {
        return col.TryGetValue(name, out int i) && i < cells.Length ? cells[i].Trim() : "";
    }

    static int ParseBool(string s)
    {
        s = Slug(s);
        if (s == "1" || s == "si" || s == "true" || s == "verdadero" || s == "x") return 1;
        if (s == "0" || s == "no" || s == "false" || s == "falso") return 0;
        return -1;
    }

    // ---------- Lector CSV (comillas, separadores, saltos de línea en celdas) ----------
    static List<string[]> ParseCsv(string text)
    {
        if (text.Length > 0 && text[0] == '\uFEFF') text = text.Substring(1);   // BOM de Excel
        char delim = DetectDelimiter(text);

        var rows = new List<string[]>();
        var row = new List<string>();
        var sb = new StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < text.Length; i++)
        {
            char ch = text[i];
            if (inQuotes)
            {
                if (ch == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"') { sb.Append('"'); i++; }
                    else inQuotes = false;
                }
                else sb.Append(ch);
            }
            else if (ch == '"') inQuotes = true;
            else if (ch == delim) { row.Add(sb.ToString()); sb.Length = 0; }
            else if (ch == '\r') { /* se ignora */ }
            else if (ch == '\n')
            {
                row.Add(sb.ToString()); sb.Length = 0;
                rows.Add(row.ToArray()); row.Clear();
            }
            else sb.Append(ch);
        }
        if (sb.Length > 0 || row.Count > 0) { row.Add(sb.ToString()); rows.Add(row.ToArray()); }
        return rows;
    }

    static char DetectDelimiter(string text)
    {
        int end = text.IndexOf('\n');
        if (end < 0) end = text.Length;
        int comma = 0, semi = 0, tab = 0;
        for (int i = 0; i < end; i++)
        {
            if (text[i] == ',') comma++;
            else if (text[i] == ';') semi++;
            else if (text[i] == '\t') tab++;
        }
        if (semi > comma && semi >= tab) return ';';
        if (tab > comma && tab > semi) return '\t';
        return ',';
    }
}