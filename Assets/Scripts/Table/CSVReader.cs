using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>SJY : CSV 파일 로드 및 문자열 데이터 파싱</summary>
public static class CSVReader
{
    #region ==== CSV 로드 ====

    /// <summary> SJY : Resources 폴더에서 CSV 파일 로드 </summary>
    public static List<Dictionary<string, string>> Read(string path)
    {
        TextAsset csvFile = Resources.Load<TextAsset>(path);

        if (csvFile == null)
        {
            throw new InvalidOperationException($"CSV 파일을 찾을 수 없습니다. Path : {path}");
        }

        return Parse(csvFile.text);
    }

    /// <summary> SJY : CSV 문자열을 헤더 기반 데이터로 변환 </summary>
    public static List<Dictionary<string, string>> Parse(string csvText)
    {
        if (string.IsNullOrWhiteSpace(csvText))
        {
            throw new FormatException("CSV 데이터가 비어 있습니다.");
        }

        List<List<string>> rows = ParseRows(csvText.TrimStart('\uFEFF'));
        List<Dictionary<string, string>> result = new List<Dictionary<string, string>>();

        if (rows.Count == 0)
        {
            throw new FormatException("CSV 헤더가 존재하지 않습니다.");
        }

        List<string> headers = rows[0];

        ValidateHeaders(headers);

        for (int i = 1; i < rows.Count; i++)
        {
            List<string> values = rows[i];

            if (values.Count != headers.Count)
            {
                throw new FormatException($"CSV 데이터의 열 개수가 일치하지 않습니다. Row: {i + 1}");
            }

            Dictionary<string, string> rowData = new Dictionary<string, string>();

            for (int j = 0; j < headers.Count; j++)
            {
                rowData.Add(headers[j], values[j]);
            }

            result.Add(rowData);
        }

        return result;
    }

    #endregion ==== CSV 로드 ====

    #region ==== CSV 파싱 ====

    /// <summary> SJY : CSV 문자열을 행과 열 단위로 분리 </summary>
    private static List<List<string>> ParseRows(string csvText)
    {
        List<List<string>> rows = new List<List<string>>();
        List<string> currentRow = new List<string>();
        StringBuilder currentValue = new StringBuilder();

        bool isInQuotes = false;

        for (int i = 0; i < csvText.Length; i++)
        {
            char currentChar = csvText[i];

            if (currentChar == '"')
            {
                if (isInQuotes && i + 1 < csvText.Length && csvText[i + 1] == '"')
                {
                    currentValue.Append('"');
                    i++;
                }
                else
                {
                    isInQuotes = !isInQuotes;
                }

                continue;
            }

            if (currentChar == ',' && !isInQuotes)
            {
                currentRow.Add(currentValue.ToString());
                currentValue.Clear();

                continue;
            }

            if ((currentChar == '\n' || currentChar == '\r') && !isInQuotes)
            {
                if (currentChar == '\r' && i + 1 < csvText.Length && csvText[i + 1] == '\n')
                {
                    i++;
                }

                AddRow(rows, currentRow, currentValue);

                currentRow = new List<string>();
                currentValue.Clear();

                continue;
            }

            currentValue.Append(currentChar);
        }

        if (isInQuotes)
        {
            throw new FormatException("CSV 데이터의 따옴표가 정상적으로 닫히지 않았습니다.");
        }

        if (currentRow.Count > 0 || currentValue.Length > 0)
        {
            AddRow(rows, currentRow, currentValue);
        }

        return rows;
    }

    /// <summary> SJY : 파싱된 행을 결과 목록에 추가 </summary>
    private static void AddRow(List<List<string>> rows, List<string> currentRow, StringBuilder currentValue)
    {
        currentRow.Add(currentValue.ToString());

        if (currentRow.Count == 1 && string.IsNullOrWhiteSpace(currentRow[0]))
        {
            return;
        }

        rows.Add(currentRow);
    }

    #endregion ==== CSV 파싱 ====

    #region ==== 데이터 검증 ====

    /// <summary> SJY : CSV 헤더의 누락 및 중복 검사 </summary>
    private static void ValidateHeaders(List<string> headers)
    {
        HashSet<string> headerSet = new HashSet<string>();

        foreach (string header in headers)
        {
            if (string.IsNullOrWhiteSpace(header))
            {
                throw new FormatException("CSV 헤더에 빈 값이 존재합니다.");
            }

            if (!headerSet.Add(header))
            {
                throw new FormatException($"CSV 헤더가 중복되었습니다. Header: {header}");
            }
        }
    }

    #endregion ==== 데이터 검증 ====

}
