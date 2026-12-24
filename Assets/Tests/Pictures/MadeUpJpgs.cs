using System;

namespace Overdue.Tests
{
    /// <summary>
    /// Three JPG files of the same picture, 20 by 12 pixels: at x, y it is red 40 + 8x, green 200 - 9y and blue
    /// 60 + 4x + 3y, give or take 6.
    /// </summary>
    internal static class MadeUpJpgs
    {
        public static byte[] Plain => Convert.FromBase64String(PLAIN);

        public static byte[] Progressive => Convert.FromBase64String(PROGRESSIVE);

        /// <summary>With restart marks.</summary>
        public static byte[] Restarting => Convert.FromBase64String(RESTARTING);

        private const string PLAIN =
            "/9j/4AAQSkZJRgABAQAAAQABAAD/2wBDAAIBAQEBAQIBAQECAgICAgQDAgICAgUEBAMEBgUGBgYFBgYGBwkIBgcJBwYGCAsICQoK" +
            "CgoKBggLDAsKDAkKCgr/2wBDAQICAgICAgUDAwUKBwYHCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoK" +
            "CgoKCgoKCgr/wAARCAAMABQDAREAAhEBAxEB/8QAHwAAAQUBAQEBAQEAAAAAAAAAAAECAwQFBgcICQoL/8QAtRAAAgEDAwIEAwUF" +
            "BAQAAAF9AQIDAAQRBRIhMUEGE1FhByJxFDKBkaEII0KxwRVS0fAkM2JyggkKFhcYGRolJicoKSo0NTY3ODk6Q0RFRkdISUpTVFVW" +
            "V1hZWmNkZWZnaGlqc3R1dnd4eXqDhIWGh4iJipKTlJWWl5iZmqKjpKWmp6ipqrKztLW2t7i5usLDxMXGx8jJytLT1NXW19jZ2uHi" +
            "4+Tl5ufo6erx8vP09fb3+Pn6/8QAHwEAAwEBAQEBAQEBAQAAAAAAAAECAwQFBgcICQoL/8QAtREAAgECBAQDBAcFBAQAAQJ3AAEC" +
            "AxEEBSExBhJBUQdhcRMiMoEIFEKRobHBCSMzUvAVYnLRChYkNOEl8RcYGRomJygpKjU2Nzg5OkNERUZHSElKU1RVVldYWVpjZGVm" +
            "Z2hpanN0dXZ3eHl6goOEhYaHiImKkpOUlZaXmJmaoqOkpaanqKmqsrO0tba3uLm6wsPExcbHyMnK0tPU1dbX2Nna4uPk5ebn6Onq" +
            "8vP09fb3+Pn6/9oADAMBAAIRAxEAPwB/gv4tZCj7T+tfjdHhb+6fyjw7w/toeueDPi1wh+1dPevVo8Lf3T924d4f20PTdL+LO6yU" +
            "/av1r0Y8Le78J+x4Lh//AGdaH5o+C/Emrbk/0j0r9To5dhex+C8O4LD6aHrfgrxJq2VH2ivUo5fhex+7cPYLD6aHpuk+JdW+wr/p" +
            "FenDLsLy7H7HgsFh/q60P//Z";

        private const string PROGRESSIVE =
            "/9j/4AAQSkZJRgABAQAAAQABAAD/2wBDAAIBAQEBAQIBAQECAgICAgQDAgICAgUEBAMEBgUGBgYFBgYGBwkIBgcJBwYGCAsICQoK" +
            "CgoKBggLDAsKDAkKCgr/2wBDAQICAgICAgUDAwUKBwYHCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoK" +
            "CgoKCgoKCgr/wgARCAAMABQDAREAAhEBAxEB/8QAFgABAQEAAAAAAAAAAAAAAAAABgEI/8QAFgEBAQEAAAAAAAAAAAAAAAAABgQH" +
            "/9oADAMBAAIQAxAAAAGjcoXVO09LHNCkEtqdp6mX/8QAGRAAAwEBAQAAAAAAAAAAAAAAAAMEBRIi/9oACAEBAAEFAotYj1hWt4ip" +
            "aRUtFUt4/8QAGBEAAwEBAAAAAAAAAAAAAAAAAAMFEyP/2gAIAQMBAT8BnTydPEz+ZOSsnpWJSvM//8QAHREAAQQCAwAAAAAAAAAA" +
            "AAAAAAIDBAUBYREhMf/aAAgBAgEBPwFFXoRV6MVfXgiO0IjtGI7XB//EABUQAQEAAAAAAAAAAAAAAAAAAAAy/9oACAEBAAY/AqUp" +
            "SlP/xAAYEAEAAwEAAAAAAAAAAAAAAAAAARExIf/aAAgBAQABPyHEzbINmDhKs//aAAwDAQACAAMAAAAQmL4//8QAFxEBAQEBAAAA" +
            "AAAAAAAAAAAAIQAxEf/aAAgBAwEBPxDAsCIQiMXML//EABcRAQEBAQAAAAAAAAAAAAAAAABREEH/2gAIAQIBAT8Q1JIkDmP/xAAc" +
            "EAACAQUBAAAAAAAAAAAAAAAAAREQIUFhsYH/2gAIAQEAAT8QkSdlp8Nkq6PAiYlCH//Z";

        private const string RESTARTING =
            "/9j/4AAQSkZJRgABAQAAAQABAAD/2wBDAAIBAQEBAQIBAQECAgICAgQDAgICAgUEBAMEBgUGBgYFBgYGBwkIBgcJBwYGCAsICQoK" +
            "CgoKBggLDAsKDAkKCgr/2wBDAQICAgICAgUDAwUKBwYHCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoK" +
            "CgoKCgoKCgr/wAARCAAMABQDAREAAhEBAxEB/8QAHwAAAQUBAQEBAQEAAAAAAAAAAAECAwQFBgcICQoL/8QAtRAAAgEDAwIEAwUF" +
            "BAQAAAF9AQIDAAQRBRIhMUEGE1FhByJxFDKBkaEII0KxwRVS0fAkM2JyggkKFhcYGRolJicoKSo0NTY3ODk6Q0RFRkdISUpTVFVW" +
            "V1hZWmNkZWZnaGlqc3R1dnd4eXqDhIWGh4iJipKTlJWWl5iZmqKjpKWmp6ipqrKztLW2t7i5usLDxMXGx8jJytLT1NXW19jZ2uHi" +
            "4+Tl5ufo6erx8vP09fb3+Pn6/8QAHwEAAwEBAQEBAQEBAQAAAAAAAAECAwQFBgcICQoL/8QAtREAAgECBAQDBAcFBAQAAQJ3AAEC" +
            "AxEEBSExBhJBUQdhcRMiMoEIFEKRobHBCSMzUvAVYnLRChYkNOEl8RcYGRomJygpKjU2Nzg5OkNERUZHSElKU1RVVldYWVpjZGVm" +
            "Z2hpanN0dXZ3eHl6goOEhYaHiImKkpOUlZaXmJmaoqOkpaanqKmqsrO0tba3uLm6wsPExcbHyMnK0tPU1dbX2Nna4uPk5ebn6Onq" +
            "8vP09fb3+Pn6/90ABAAC/9oADAMBAAIRAxEAPwB/gv4tZCj7T+tfjdHhb+6fyjw7w/toeueDPi1wh+1dPevVo8Lf3T924d4f20P/" +
            "0PqzS/izuslP2r9a+Bjwt7vwn1eC4f8A9nWh+aPgvxJq25P9I9K/U6OXYXsfgvDuCw+mh//R5jwV4k1bKj7RX1NHL8L2Pp+HsFh9" +
            "ND03SfEurfYV/wBIr04ZdheXY/Y8FgsP9XWh/9k=";
    }
}
