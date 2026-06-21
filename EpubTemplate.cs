namespace NarouDownloader
{
    /// <summary>
    /// EPUB構成ファイルのテンプレート。日本語小説向け。
    /// </summary>
    public static class EpubTemplate
    {
        public static string container = "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n" +
            "<container version=\"1.0\" xmlns=\"urn:oasis:names:tc:opendocument:xmlns:container\">\n" +
            "<rootfiles>\n" +
            "<rootfile full-path=\"OEBPS/content.opf\" media-type=\"application/oebps-package+xml\"/>\n" +
            "</rootfiles>\n" +
            "</container>\n";

        public static string sgctoc = "div.sgc-toc-title {\n" +
            "font-size: 2em;\nfont-weight: bold;\nmargin-bottom: 1em;\n" +
            "text-align: center;\ntext-indent: 1.0em;\nmargin-top: 1.0em;\n}\n\n" +
            "div.sgc-toc-level-1 {\nmargin-left: 0em;\ntext-indent: 1.0em;\n" +
            "margin-top: 0.2em;\nline-height: 1.6em;\n}\n";

        public static string Stylesheet(bool vertical, bool gothic)
        {
            var sb = new System.Text.StringBuilder();
            if (vertical)
            {
                sb.AppendLine("body{");
                sb.AppendLine("margin: 0; padding: 0 1em 0 0;");
                if (gothic)
                    sb.AppendLine("font-family: \"@ＭＳ ゴシック\",\"@MS Gothic\",\"ヒラギノ角ゴ ProN W3\",\"HiraKakuProN-W3\",sans-serif;");
                else
                    sb.AppendLine("font-family: \"@ＭＳ 明朝\",\"@MS Mincho\",\"ヒラギノ明朝 ProN W3\",\"HiraMinProN-W3\",serif;");
                sb.AppendLine("line-height: 1.8em;");
                sb.AppendLine("writing-mode: vertical-rl;");
                sb.AppendLine("text-orientation: mixed;");
                sb.AppendLine("-epub-writing-mode: vertical-rl;");
                sb.AppendLine("}");
            }
            else
            {
                sb.AppendLine("body{");
                sb.AppendLine("margin: 0; padding: 0;");
                if (gothic)
                    sb.AppendLine("font-family: \"游ゴシック\",\"Yu Gothic\",\"ヒラギノ角ゴ ProN\",\"Hiragino Kaku Gothic ProN\",\"メイリオ\",sans-serif;");
                else
                    sb.AppendLine("font-family: \"游明朝\",\"YuMincho\",\"ヒラギノ明朝 ProN\",\"Hiragino Mincho ProN\",\"MS P明朝\",serif;");
                sb.AppendLine("line-height: 1.8em;");
                sb.AppendLine("}");
            }
            sb.AppendLine();
            sb.AppendLine("h1{");
            sb.AppendLine("display: block; font-size: 1.2em; font-weight: bold;");
            sb.AppendLine("line-height: 1.6em; margin: 1.6em 0 0; text-align: center; text-indent: 0;");
            sb.AppendLine("}");
            sb.AppendLine();
            sb.AppendLine("p{");
            sb.AppendLine("font-size: 1.0em; line-height: 1.8em; margin: 0.2em 0 0;");
            sb.AppendLine("text-align: justify; text-indent: 1.0em;");
            sb.AppendLine("}");
            sb.AppendLine();
            if (vertical)
            {
                sb.AppendLine("div.introduction, div.postscript {");
                sb.AppendLine("font-size: 0.83em; color: #555;");
                sb.AppendLine("float: left; margin: 0.25em; margin-left: 1em;");
                sb.AppendLine("padding: 0.5em 1em; border-top: 3px solid #ccc;");
                sb.AppendLine("font-family: sans-serif !important; text-align: left !important;");
                sb.AppendLine("height: 70%;");
                sb.AppendLine("}");
            }
            else
            {
                sb.AppendLine("div.introduction, div.postscript {");
                sb.AppendLine("font-size: 0.9em; color: #555;");
                sb.AppendLine("margin: 1em 0; padding: 0.5em 1em; border-left: 3px solid #ccc;");
                sb.AppendLine("}");
            }
            sb.AppendLine("div.introduction p, div.postscript p { text-indent: 0; }");
            sb.AppendLine();
            sb.AppendLine("rt { font-size: 0.6em; }");
            sb.AppendLine();
            sb.AppendLine(".cover { text-align: center; width: 100%; margin: 0; }");
            sb.AppendLine(".img { width: 100%; text-align: center; margin: 0; }");
            return sb.ToString();
        }

        public static string toc = "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" +
            "<!DOCTYPE ncx PUBLIC \"-//NISO//DTD ncx 2005-1//EN\"\n" +
            "\"http://www.daisy.org/z3986/2005/ncx-2005-1.dtd\">\n" +
            "<ncx xmlns=\"http://www.daisy.org/z3986/2005/ncx/\" version=\"2005-1\">\n" +
            "<head>\n" +
            "<meta name=\"dtb:depth\" content=\"0\" />\n" +
            "<meta name=\"dtb:totalPageCount\" content=\"0\" />\n" +
            "<meta name=\"dtb:maxPageNumber\" content=\"0\" />\n" +
            "</head>\n<docTitle>\n";

        public static string content1 = "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" +
            "<package version=\"2.0\" unique-identifier=\"BookId\" xmlns=\"http://www.idpf.org/2007/opf\">\n" +
            "<metadata xmlns:dc=\"http://purl.org/dc/elements/1.1/\" xmlns:opf=\"http://www.idpf.org/2007/opf\">\n";

        public static string content2_head = "<meta content=\"1.9.10\" name=\"Sigil version\"/>\n" +
            "</metadata>\n<manifest>\n" +
            "<item id=\"ncx\" href=\"toc.ncx\" media-type=\"application/x-dtbncx+xml\"/>\n" +
            "<item id=\"sgc-toc.css\" href=\"Styles/sgc-toc.css\" media-type=\"text/css\"/>\n" +
            "<item id=\"Stylesheet.css\" href=\"Styles/Stylesheet.css\" media-type=\"text/css\"/>\n";

        public static string chapter = "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" +
            "<!DOCTYPE html PUBLIC \"-//W3C//DTD XHTML 1.1//EN\"\n" +
            "\"http://www.w3.org/TR/xhtml11/DTD/xhtml11.dtd\">\n\n" +
            "<html xmlns=\"http://www.w3.org/1999/xhtml\">\n<head>\n<title></title>\n" +
            "<style type=\"text/css\">html, body { margin:0; padding:0; }</style>\n" +
            "<link href=\"../Styles/sgc-toc.css\" type=\"text/css\" rel=\"stylesheet\"/>\n" +
            "<link href=\"../Styles/Stylesheet.css\" type=\"text/css\" rel=\"stylesheet\"/>\n" +
            "</head>\n<body>\n";

        public static string cover = "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" +
            "<!DOCTYPE html PUBLIC \"-//W3C//DTD XHTML 1.1//EN\"\n" +
            "\"http://www.w3.org/TR/xhtml11/DTD/xhtml11.dtd\">\n\n" +
            "<html xmlns=\"http://www.w3.org/1999/xhtml\" xml:lang=\"ja\">\n<head>\n<title></title>\n" +
            "<style type=\"text/css\">html, body { margin:0; padding:0; }</style>\n" +
            "<link href=\"../Styles/sgc-toc.css\" type=\"text/css\" rel=\"stylesheet\"/>\n" +
            "<link href=\"../Styles/Stylesheet.css\" type=\"text/css\" rel=\"stylesheet\"/>\n" +
            "</head>\n<body>\n" +
            "<div class=\"cover\"><img alt=\"cover\" src=\"../Images/cover.__COVER_EXT__\" width=\"100%\"/></div>\n" +
            "</body>\n</html>\n";
    }
}
