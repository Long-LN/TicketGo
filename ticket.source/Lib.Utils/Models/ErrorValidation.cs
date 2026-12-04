using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using Lib.Utils.Enum;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Lib.Utils.Models
{
    public class ErrorValidation
    {
        public ErrorValidation(string field, string message)
        {
            Message = message;
            Field = field;
        }
        public string Field { get; set; }
        public string Message { get; set; }
    }

    public class ValidationResultModel : ResponseData
    {
        public List<ErrorValidation> Errors { get; }

        public ValidationResultModel(ModelStateDictionary modelState)
        {
            var listErrors = modelState.Keys
                    .SelectMany(key => modelState[key].Errors.Select(x => new ErrorValidation(key, x.ErrorMessage)))
                    .ToList();
            ResponseCode = EResponseCode.INPUT_EMPTY_OR_INVALID.Id;
            Description = listErrors.FirstOrDefault().Message;
            Errors = listErrors;
        }
    }

    public class ValidationFailedResult : ObjectResult
    {
        public ValidationFailedResult(ModelStateDictionary modelState)
            : base(new ValidationResultModel(modelState))
        {
            StatusCode = StatusCodes.Status200OK;
        }
    }

    public class ValidateModelAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            if (!context.ModelState.IsValid)
            {
                context.Result = new ValidationFailedResult(context.ModelState);
            }
        }
    }




}
