// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using AnointedAutomation.DataMapper;
using AnointedAutomation.Logging;
using AnointedAutomation.RulesEngine;

namespace AnointedAutomation.ETL
{

    /// <summary>DataMapper converter that performs the explicit typed cast of a Cast step.</summary>
    internal sealed class TransformationCastConverter : IValueConverter
    {
        private readonly int? targetScale;
        private readonly FieldType targetType;
        private readonly string fieldName;
        private readonly string stepName;

        public TransformationCastConverter(FieldType targetType, int? targetScale, string fieldName, string stepName)
        {
            this.targetType = targetType;
            this.targetScale = targetScale;
            this.fieldName = fieldName;
            this.stepName = stepName;
        }

        public string Name
        {
            get { return "cast-to-" + targetType; }
        }

        public ConversionResult Convert(JsonNode? value)
        {
            if (value == null)
            {
                return ConversionResult.Success(null);
            }

            try
            {
                return ConversionResult.Success(TransformationValues.CastNode(value, targetType, targetScale));
            }
            catch (TransformationException ex)
            {
                LogMessage.Warning("ETL.TransformationCastConverter: casting field '" + fieldName + "' in step '" + stepName + "' failed.", ex, ("step", stepName), ("field", fieldName), ("exceptionType", ex.GetType().Name));
                return ConversionResult.Failure(ex.Message);
            }
        }
    }
}
