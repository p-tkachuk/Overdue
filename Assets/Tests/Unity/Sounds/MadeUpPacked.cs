using System;

namespace Overdue.Tests
{
    /// <summary>The stairs of <see cref="MadeUpSounds"/> as an MP3, made for these tests out of nothing but tones.</summary>
    internal static class MadeUpPacked
    {
        private const string STAIRS =
            "//MwxAAOCE6UX08YAAGn22wAQ9D0PNM0zTUa4FsAWwCMCGDnEPIWo2ePEBAEAQDEHw+fynLn+UdOdPnOXfwxy7+c6fd0qsEM" +
            "MIMMAAGV//MyxAgQmNacVZpoACX37/QVYHySBUyfk2CCx8lAGHKbT3J3oOkFdBWfySJYkvyRHqPUy/y8XjEul34iCoKs/LBU" +
            "FREe/4K1hqNCAAPMAf/zMMQHEEhaLAHfAACAANnJgF4FwYIiBmGDqhPBgVoG2YYyIFGqMnophuwZKYOkAvmAhgGhgG4CYHAN" +
            "QOABQAAKhgAU70dsql3KCoPAIP/zMsQGDqhaCADX+CSmVJG6imBUgfRjuw2yYV8DvmGODsZ7BnFUYmkFTnV4gamSJl0pGMha" +
            "YVByYLWlNXGs93//RWur2TNGhQYxOCOMCwD/8zDEDQ3oWgwA1/gkG0x4UOeMKPBjDCKRz43bnizMK7CljZUDMxoYxoTTC4oM" +
            "AA9VJqKvnltc+nWY4kGJEAh2cgEYGCAMmPwAFxhQQKr/8zDEFg2QWgwA1/gkmCsDuJhK3ZMYEUFTmQ4EYiQpg8lAQVjISL7q" +
            "/XC917sqg5g5fABEzPDjlsTAvgKAx6EPNMJDA/DAJRw43DDkJML/8zLEIA4wWgwA1/YkIgn41nvMMdgahiAkCoiCAJKxZ72X" +
            "+3//qqF9GHomAEBTBIHjEkeT3jJDOYNTAhwyE2CVpEMHtBDzwVjOozBDAqBT//MwxCkNOGYgAO/0QZGVw3SfbpK9SMsGVULJ" +
            "LbbZBDcucRpbtLsLntwMNHTpp8LCgkoMeZLDg9nY6xoQgTUCyg+YgUkSjmpQ11k7KHae//MwxDUaKQKNGN6McUduPSB/wIMA" +
            "wMcECyQQDkggENTIGrIFrJlYmZKZkoByOQsknIpIqScikkLI7N6uzqy12doFCEFOSW1jUELEsyWY//MyxA0R6LaaWB7GT9QC" +
            "BC4zUTN+NTqXcFTqdWnajmnGaksNYYlqawwsNQwEKKgRNFMVRSktSk0RJLulFM39mNN6sxqz/9vV///6j7s4fv/zMMQHDYBy" +
            "MADv9oHXgYAgWYMBIYcieY8FkabzKZVwjfmLYg8ZgigGUb5JHO/p4eGZgHFv2IP/GJfTif///KKrqQAgACQKDQEDUwFGQ//z" +
            "MsQSDUBuMADv+IEGjfMccKMUKW5DCjQkYwAgCZDEma2LZwgpgpJCwRWc8snsEf//+62JQ1BMAgcBhaCi8ZYApq8VHtnafpcC" +
            "ZwHA+mL/8zDEHw1YeiwA57iAngrmR1KYHtBlOTGChKIQAvF4o7U5f4r///qO2xBqadgBBUwYDQw9Gkx+OI1Dv8ywRYjMXbCW" +
            "TBKAPA0koDY8HN//8zDEKg3QciwA7/iBLJMhBAIBauHHhyN04mr///yjLEkiQIAoFBIwACcwNFAwoLcyPo4xdxNqMMBB5DAN" +
            "gHEDLxyjme4xgJyEgVk0Cz3/8zLEMw0gbjQA7/aBYpo87D76Q6194G8TnZUiODABABEgYWPHCin05Rm/wUmSoQm0sJkUkEFh" +
            "nYGZQRAkdAIANBCw7euPAEJcuSRSG5dD//MwxEAZ6MZYCNd2g/MTsvuXqe5YpMbdxHAHFkcg8sjkLIAeQsRRyFkaeQsjksWZ" +
            "1/GdXLUsAWy22j9YODkUBdFrqXMxAgKOLxSBnQ6a//MwxBkToOq9uEZMc0yZ/YmQEa4QUHRwQAsKaEw19HGBUAo5ZGAoFQCh" +
            "KyJiRsJGwRZcgQoolhCiqWWYqhlu2i3dtf60kjpYH8NEAqiw//MyxAsNMH4sAK/4oDGyNAEJgAgnMBOABTA7QFUxNYdDNKDA" +
            "wTrweNBgMDHwDD8wUAC6it8Qzf////xyrVYk6IyAGBVp1dqaG4GnLZgSwP/zMMQYDbB+JADf+KBJmCegqxi9yOka0GEPHtEe" +
            "apHBlAIhhOEgYlosC7Vl/////eWVLLndTGMMF05uZTPZGM2FUwIYDJMDRCOjDlHnI//zMMQiDfh+JADn+KA2TDpjgT/MunIx" +
            "IOTAoUTdaEny207c/rUkeK47A98DDwcA6qFgYgQMwCcwEAC5BAS0YLzB8GMRB+BlmImEj4YDIf/zMsQrDbB+JACv+KCYAEBg" +
            "UGg4BoWNTor//////eErfRKswp4PdejSTsDIBgCoCiYF8C/GIqrGBoWAUwc3VZnAkGNxKYcChg8Flk0fHHv/8zDENg2YfigA" +
            "3/igFf7oonCVF4EIDAgvAMZsIBJxAweQjAdwCIwUAA+MZdG7DYOgLA+qGTWgAAy3MYAAwqBwSA0qIDqKDkgAe2//4AH/8zLE" +
            "QA3YfiQAr/ig+iIKCgoLnvaBJFRnE0EY8h/IxDDOIER4f2ju26dQdU6x1iM4Zw5AGAQFBIgb2oIECBAgRo0aMnRo5zy5ro0a" +
            "NGjQ//MwxEoZ8TLGXkYSryBAwACPgAAAAB4eP/w8PDw8AEf/wAAAAB///xw8PgHCAJttt///6qiIBAMzMzOVdwXVuU0NDoB8" +
            "J1sEiLbLqYk7//MwxCMWAQbCWDYMs8g8sZiT+y3laNRqGn+f6MxmMgEAkSKM13mZIkSJyQUFDf4FBQUCgpv/4KCgoUFP/woK" +
            "CgoF//1lwg48ihQKAACR//MyxAwOMJ4sAKf6wOBiEhgDYCOYBwBIGA7gvJgtyKQZNoLsmtoSHpYElCMjw1DwSkQBK0ue/Eor" +
            "6sZc/rKVgkOI6AYKARgEFgwMBEzFV//zMMQVDHCeMAAHuoiKD0HRbMFHhO3yqMhg7MNwUMFADBwDJWtOk1ylyv/V2SRFxWPJ" +
            "QDwAmPAHA0BDGBTAHZhUYyEawaCfmrFKmvp7GP/zMMQkDQieMAAH+mycK5g2ERgMBZbJQFrVW1ZtVf/9RNjkE2OYFkYGYwHm" +
            "5gGQBkYDGAymBsAeBhhpNia/mHoG/kzmwRzGDIlgwGhkBf/zMsQwDgCeLACf+sBVBn7wQ3L7Hf/VPDkibEiGDFGfpgLAdGBm" +
            "D2YNwohi093nPeokYpwL5loAOCQc5QCgTALJYqfeSH5XU2r+m11fnYf/8zDEOgzYnjAABjxomtL5TuKgA5VAcFATzAXD0MP7" +
            "Lk6Xj8gQxR0URJjmFxhUB5gaABb1OpxZFT3LtMiytQGwA7bbctsuH2DDVhAOKkz/8zLERw2YnjQAD7qJ77oSqTP+6DotXLUD" +
            "jWcwbi3BlmhRQwiTx5A4ZgHIBUI0i2YO636pGfu83jlwbD0CP/JJbF4xQzs/SXbVinuXrFe5//MwxFIZqRaRuDbyiY26k4BO" +
            "ByBgwtORlIyFtltkdF9c2gBJEBpd+Iaw1jlyoZMFDXK9IyM2xJGRkhASqrc2KruenC0S2wlKorKkkpRK//MwxCwOWKq6WADy" +
            "U1VSQkkls6lFUlmS2RV1///8sBakELAEdA26MA1AJDAZgC0wNkBWMKEB8zaQhHww3oBdP9CA7gMxDzARMcCklW7a//MyxDMM" +
            "wKYsAJ/24KdCoFACmAmAUYEQDZgaAkmB+EYYNwo5iktjHtf66Y4YyBt0uY2gFgPKwEOFRYCXqqUugBgAsDAEgkATBUAwMAdA" +
            "i//zMMRCC+iiLAAHtsQwHwFeMGxHZzSOUMgwmUG9OwtDWWEzo8MgGDGQUMDFY6BDuSABhAANgEASMArAEAgDBMDZACTCigOw" +
            "2ogJDMOEAP/zMMRTDICiKAAH9sSw4GEzOwSMch0wWGQYDEd2waqnQBAAMz0jgfMA6ARzAUwH4wJwEhMHLF/jSzzZswncFeMC" +
            "oAgTAPQC4DAAqQwGAP/zMsRiDKCmLAAH+MQkvkwXdQbvtvCppnThOwgGLDmALK5iifeRsPcYwEBjB6PNe04UCICC4gCQYGQM" +
            "ODBILIAArle8QikTo43WpBrD8cH/8zDEcQzYpiwABn7AAEM+EdMWDtGSHTNonpFB28sqfwH6SJfZZC+w+wDwB4kiWRpIE4g9" +
            "hlJnJIoBuOgCbbbAAf/msWGFICdZDr7Qeyn/8zDEfhoZTni4HxjN//x1ytbVVLkr1gKTr5JSq+u2WNL2ZTCHapIeoVqtKe5r" +
            "MOOVJH6iMhCxsUqExY0QuRTQpNLPQwRWytq0yRVEmiz/8zLEVhnBTsJeHhK3ooLKsJUUaYaaVbRa3e72O/v93Ju5ffhdaKAG" +
            "WeFGAggFJgUwEIYbAFOmGtOKRgYoL4YCUA9mARgGhgBgAuAQAYv6//MwxDENsMYoAAY+xLmjt+dtcv/dyrLYU1ZWsoABRoAu" +
            "BQDyYFCAiGIwhbxo3sKGYaAD0mBngVhgMACqeNhsKmOIg670ph6W9v/8aaVR//MyxDsNcMYgAAfyyBeJmKOwiADzAAQDYwCI" +
            "DPMLMBWzT2krgw4UEoMDEAbTAUwDI6FzRGBQqdUJmoza5f/C/ZiL0LzRAEIAWCACQwAkBf/zMMRHDSjGKAAH8sjzALgS4HBu" +
            "ZrV45+YfoBRmBmgIRgKQA+cpQCdDAlYYXNyrFf/Oko5IyNDAEjmIwa/ZgHAEIYEmDFmANgzRskhi2f/zMMRTDSDCKAAH8siI" +
            "ogFZgZwAGAgJoHAIIkALIWridSIUOSr/wp7E2yhE8CBGSmblxgIoDeYFUCkGDrBG5pAqncYX8BtGA6gFJgDgAP/zMsRfDUjC" +
            "JAAGfsRBgAOpY093Ifp7GdUCrwHrbQAERE+XcUFBQyiw7BWAuiJyXK3/UvM9HZHI5hnCnZbdg8blnOzbtuW/8Py+xzOnRXT/" +
            "8zDEaw0IwigABn7EV1B1ju/OSt22ds7a+79PnuvT09PT28/zr09PTh/A8PD+AYeH+AB4f8ADH/gAD/4ACf+ACK4AXW0AD//+" +
            "qr/1VVX/8zDEdxo5WqmeAjRXXokAiRIklvo4kSJU0GluUUlsl4UiS3II3lD6mmaatfet8zuWmSdGciSDUQhKJx97JyDUCINh" +
            "GJz2nJJEkSTI+en/8zLETxpxiqGeNpkHqytWrbWna1Wug3QUFBfBQUFdiCgv9BQX/BQW///5Ko8MAoJBDFwgzAFNbAjrhMxn" +
            "wbjmoTgPgsHIxxACDCjBFMCk//MwxCcNMNIsAAb85RZCwMQUDfFAKWZR25Vu///8YswVBYAhAIHQKeGCRpgUjjGMF/EZHZCR" +
            "gNBHmAABcEAUCQKxgcAGiwBrHp2+rf////MwxDMMKNI8AAb85fji80EC2yIAMhDTTjQ5+HMX4bQ44+/jzsIGMa0LEwsAfDBM" +
            "BiMDsF0wOAyjAEAkVPGKcDHK///6zgpfFpTEDTJm//MyxEMNmNIsAAb85Y0jc5vowxBlzTp5fNygdcwzwbjAqAFCoBhgOAQm" +
            "BeDIYAoAzJZcLv//+u/jJ1+oMhYYMPQTNJIwJkHdMPUQeTFmwv/zMMRODLDOOAAGvOUvMC2ApjAVQFUwDEArMA0AHDAPQEkB" +
            "ACa/J+wGVfZvMRrB+IX+AGBADIQNSCA7Bkw5wfjWYVGOCkJAHD2mCWAmBf/zMsRcDcjSOAAG/uUCUKgVGAEDqOAHt2ktBd16" +
            "QsoD9xgLbWgAf////Nh2nYt6yyB5yIWeYakMAbPuweBRkAyIlrsetrJZdX6DjP32isj/8zDEZg1Y2jwABTzJ5ZUu5XkN05FO" +
            "2dNQZY1t6H1gZ+H/BQhEo+KBGWJTZIRlUR4nQJrObRqKtMI1E5PIyLFhiSpUhdWnVUQTC0IJphL/8zDEcRpZkrm+NhMrHepp" +
            "TEYlHY5E4o6Q8PYlBQ5uwE6AIAy+yfq0GHuRDEXls0OS0Lf4NDVYv/zJSszdkVb9Y42p2BmShgAEYB8CZGL/8zLESA446ng4" +
            "AHjFawB2YC+AdGAugaxgdFFCaWoEhHe+mZXGAIhcAtGCKKRTvf1jZtS2HmWlojAOgYwxKYBLMBdAPjAZwNIwSacTNf4C//Mw" +
            "xFEMQOoYAAf1BCw/nk0awww8tUrbHp2LWX//////rv1jZppbDzEQCAAGAbA7RiMwC2YC2AgGA3gZRgrkoCbj8EHHLOJlpUYY" +
            "Glll//MwxGENMOYYAAf1BEsapYtZf/////+u/WONNSw01kGgABgEwO0YcoArmAkgGxgMoFIYKw8cm49A1RyiyZWOGGA5cZdM" +
            "uqy6z2r9Y400//MyxG0NsOYYAAf3BKYaZSFQAQwCAIOMNAAYTARQDgwGkCYMF8bhTfegYI6RPMxGDDgMt8rmRTNNZ7UVYAFH" +
            "gH/JPz2kU6EU6AcYBBoHCv/zMMR4DFDqHAAH9wQinGi4wCTdGokJARkKTIFb5zwJAYAgIPggHFoQgJoSItNSB/wIIPJsm0Pb" +
            "YememYgenEPD6CDAceCIAigdMggemf/zMsSHDFjqHAAH9wSJwjSI06RGkZZwzwwz51WWkBf7AAWzXD7L2R9IzSq1qUX/ri2a" +
            "4tK9XwhoKk4V0dQD+H8uXKJNiNBi23jedY3kkpL/8zDElxjRloD8Lw0nIyTeOI3UafyOP1ZTqypjQhMkRohaITJE0QuInokq" +
            "JKiRJUSVCiS5Y45Y5ZY5Yv1QvU4KmqNQ9EaA6CAfTCTAkMf/8zDEdBg5ksB+A9K/2IdP+ofIx2AOjBOC0MEYEwwRgXTABASQ" +
            "EsCfWPXeq/wl72MmSOITQZEYBIIpgQBEGCeKmYe0jxuYRbmJAKsYVAT/8zLEVAx5AjwABj0hwPH5GKOAeJA+EQD6UDQ3kh+n" +
            "qbX90DwtaU2RFFpBwGpgegBGEcB2Y+JTB/ck1mOeBKYI4V5gygmmCyC0YAgCZe5g//MwxGQNYQo0AAZ9IC+0pucW/OWN+yVB" +
            "CKJAGswEgUDAxCfMGwYAxT6Qzm/nOMXcY8wywwwMjyYuQEQOCTGgJES1+OvDkor6/Uy8TWVB//MwxG8MwQI8AAY9IVCoOiDg" +
            "NjA6ALMI0E4x5jDT96LaMcIAowPgqDCABMMGgFkwCQEi6q5nZlV3qqr8KeBHWWCGTgjBgGgbmBIDkYK4//MyxH0NgQowAAZ9" +
            "II+Yjz4BxMO1mJ0JYYTQTRjWgAGIiA6EAwDQB6oG/gSN05EACSWwAT/AAf/nPkId5A4HBRjhwOBwUUBw+HxdhMBwD//zMMSJ" +
            "DMkCPAAGPSHIc/Co/g4Ar/MOW1tIdFMG0aOc/57/0BITt7BAghnhCAYiFwDgDDZhcLgmGyeRAKBWT6oQCgkY6iBAxk0aNHCO" +
            "Hv/zMMSWDUECOAAGPSF8AP8AEcAHZwAJJawGv8AB//UpWylKyCQeDxUEg8AQeqUxjL+UuONAzqJrth66raBIjBMByTvU7+w1" +
            "LqbuNLSx/v/zMsSiGjnaul4uE0Pjn///4BgBAaJrIQsGibVRSKRSzaEUkrOLIiJDlIkSKXisiOxBXRRXhRvApf////52QGAm" +
            "gApQApiQByYA6AEGAMj/8zDEexkh3rZeLlNHCAYAEBbiANMMS4pjTF04CpvEAwC4TBACSsVG5lGh/////vJeYBkAcCQBgTAD" +
            "4OAGTAAgCcUAgDAOwnUy/t9UOr7/8zLEVwzxDhgAB/kkUxhMMBHwQEFw1N2aQu8qzlBgEoCqEAD4kAGCwAMIQBYwAUBlMBeC" +
            "CDQEmiE+66MrOzCBQCgpdxYjT4pfwiZgEADo//MwxGUMSQ4gAAf3JAYAUBwAOliWAA8wBQBYMCFB2zUpV/w52qTHwyMJhEwE" +
            "Ai5ap2WRexXOIGAMgSJgA4AGWQVjEAAIYBGAkmBSAzhs//MwxHQLQQ4kAAf3QC0qLneEgZRFZhoGGBwCW0VI1+HM1f//////" +
            "///////6j+CAB4wCAMDA4AYLcGAaAKYMIjpjjjanD+vwYvgsRhlA//MyxIgLWQ4kAAf5QFSCcwDwHQ4BtGdJO3UVDQkEgkEk" +
            "cAATEgkAAAxoVvhOI46uNgcESnH4jDDzJPj1GDHAkYmu0pDkOjIMTAcQ7sYoLv/zMMScC1EOJAAH+UAyaY9wkJ+iipf8e5kS" +
            "hxE3RMS6cpL/8pkoUiUTLC+5uiy1JKdFf/8wQQWbppGkgaOKNiQiEIThCzCEKiEpCE85f//zMMSvDlEOSAFA8AD///uMc9Sl" +
            "SyJrbVQoVQRDLAWBITJhVFYKgqWDn/K+HevwakxBTUU0LjCqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqv/zMsS2GXoS2l+HaAOq" +
            "qqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqr/8zDEkgxx" +
            "BgAjwUgAqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqqo=";

        /// <summary>The bytes of the file.</summary>
        public static byte[] Stairs() => Convert.FromBase64String(STAIRS);
    }
}
