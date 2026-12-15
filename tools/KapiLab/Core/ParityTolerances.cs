namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;


internal sealed record ParityTolerances(string Schema, string Version, double GreedyMaximumTokenMismatchRate,
    double TeacherMaximumAbsoluteLogitDifference);
