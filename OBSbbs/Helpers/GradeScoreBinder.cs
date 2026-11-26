using System.ComponentModel;
using System.Globalization;
using System.Web.Mvc;
using OBSbbs.Models.ViewModels;

namespace OBSbbs.Helpers
{
    public sealed class GradeScoreBinder : DefaultModelBinder
    {
        protected override object GetPropertyValue(ControllerContext controllerContext,
            ModelBindingContext bindingContext, PropertyDescriptor propertyDescriptor, IModelBinder propertyBinder)
        {
            if (propertyDescriptor.Name != nameof(NotKayitSatiri.Puan))
                return base.GetPropertyValue(controllerContext, bindingContext, propertyDescriptor, propertyBinder);

            var key = bindingContext.ModelName;
            var value = bindingContext.ValueProvider.GetValue(key);
            if (value == null)
                return null;

            bindingContext.ModelState.SetModelValue(key, value);
            var submitted = value.AttemptedValue;
            if (string.IsNullOrWhiteSpace(submitted))
                return null;

            // Browser number inputs post a dot. Continue accepting a Turkish comma without grouping.
            var parts = value.RawValue as string[];
            decimal score;
            if ((parts == null || parts.Length == 1) &&
                decimal.TryParse(submitted.Trim().Replace(',', '.'),
                    NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
                    CultureInfo.InvariantCulture, out score))
                return score;

            bindingContext.ModelState.AddModelError(key, Ui.Text("InvalidGradeScore"));
            return null;
        }
    }
}
