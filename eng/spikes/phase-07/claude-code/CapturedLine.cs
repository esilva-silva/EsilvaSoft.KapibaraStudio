// Spike P7-CL0-01 — helper carregado por Add-Type nos scripts PowerShell deste diretório.
// Fora da solução principal: não é compilado pelo EsilvaSoft.KapibaraStudio.slnx e não adiciona dependências.
// Inicia um processo sem shell, com argv estruturado (ArgumentList), captura stdout/stderr por linha com
// carimbo de tempo relativo e, opcionalmente, coloca o processo num Job Object com KILL_ON_JOB_CLOSE (Windows).
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace SlopSpike
{
    public sealed class CapturedLine
    {
        public double Ms;
        public string Stream;
        public string Text;
    }
}
