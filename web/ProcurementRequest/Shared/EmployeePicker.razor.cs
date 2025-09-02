using CommScope.AppHelper;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Syncfusion.Blazor.Grids;
using Syncfusion.Blazor.Inputs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using ProcurementRequest.Common;

namespace ProcurementRequest.Shared
{
    public partial class EmployeePicker
    {
        /// <summary>
        /// Represents an item in the search reuslts
        /// </summary>
        private class EmployeeSearchResult
        {
            public Guid EmployeeGuid { get; set; }
            public string Text { get; set; } // used as the display in the list, which will be made up of the employee's full name and possibly their employment status if not active
            public string PositionText { get; set; }
            public string OrgLevel4Text { get; set; }
        }

        // Following fields represent the model for the component
        [CascadingParameter]
        private AppSettings AppSettings { get; set; }

        private bool isDisplay;

        private bool showGrid;

        private bool showCancel;

        private string nameDisplayText;

        private string searchEntryText;

        private List<EmployeeSearchResult> gridData;

        private SfGrid<EmployeeSearchResult> theGrid;  // this is a reference to the grid component, so we can get it's selected items

        private SfTextBox theSearchEntry; // this is a reference to the search text entry component, so that we can set the focus to it

        private string searchEntryCssClass;

        // Represents the selected employee
        private Guid? _employeeGuid;

        [Parameter]
        public Guid? Value
        {
            set
            {
                _employeeGuid = value;
            }
            get
            {
                return _employeeGuid;
            }
        }

        [Parameter]
        public EventCallback<Guid?> ValueChanged { get; set; }

        [Parameter]
        public bool AutoSelect { get; set; }

        [Parameter]
        public bool RetrieveNonActiveEmployees { get; set; }

        /// <summary>
        /// When set to true, will set the focus on the text entry field OnInitialized
        /// </summary>
        [Parameter]
        public bool SetFocus { get; set; }

        /// <summary>
        /// By default, the change button will not be available. Only the clear button will be available.
        /// </summary>
        [Parameter]
        public bool ShowChange { get; set; }

        [Parameter]
        public bool ShowClear { get; set; }

        /// <summary>
        /// Call this method on the component to draw the user's attention to it, alerting them to select a value
        /// </summary>
        public void SetAttention()
        {
            searchEntryCssClass = "e-error";
            theSearchEntry.FocusAsync();
        }

        /// <summary>
        /// This is used to communicate with the containing EditForm component, for validation purposes
        /// </summary>
        [CascadingParameter]
        private EditContext CascadedEditContext { get; set; }

        private FieldIdentifier _fieldIdentifier; // represents the field that the value of this component is linked to 

        /// <summary>
        /// The value of this expression will be set by Blazor, which identifies the field this component is linked to, for validation purposes 
        /// </summary>
        [Parameter]
        public Expression<Func<Guid?>> ValueExpression { get; set; }

        protected override void OnInitialized()
        {
            // Set the fieldIdentifier based on the ValueExpression supplied by Blazor (for validation purposes)
            if (ValueExpression != null)
            {
                _fieldIdentifier = FieldIdentifier.Create(ValueExpression);
            }

            searchEntryText = string.Empty;

            showGrid = false;
            showCancel = false;

            UpdateControlState();
        }

        private void OnSearchEntry(ChangeEventArgs args)
        {
            // We need to make sure we keep the bound value up to date on any text entry, so that is has a value when the enter key is hit
            // Bound fields only get updated when the control loses focus
            searchEntryText = args.Value.ToString();
        }

        private void SearchEntryKeyUp(KeyboardEventArgs e)
        {
            // This event is here just to capture the Enter key being used

            if (e.Code == "Enter")
            {
                GetResults();
            }
        }

        private async Task OnSelect(RowSelectEventArgs<EmployeeSearchResult> args)
        {
            List<EmployeeSearchResult> selectedResults = await theGrid.GetSelectedRecords();
            EmployeeSearchResult selectedEmployee = selectedResults.FirstOrDefault();
            _employeeGuid = selectedEmployee.EmployeeGuid;

            UpdateControlState();

            await ValueChanged.InvokeAsync(_employeeGuid);
            // Only notify if ValueExpression and CascadedEditContext are not null
            if (ValueExpression != null && CascadedEditContext != null && _fieldIdentifier.Model != null && _fieldIdentifier.FieldName != null)
            {
                CascadedEditContext.NotifyFieldChanged(_fieldIdentifier);
            }
        }

        private void GetResults()
        {
            // Hide the grid
            showGrid = false;

            // Only do the search if the user has entered some search text.
            if (searchEntryText != string.Empty)
            {
                int personnelNumber = -1;
                List<EmployeeSearchResult> employees = new List<EmployeeSearchResult>();

                // See if the user has entered a name or a personnel number.
                if (int.TryParse(searchEntryText, out personnelNumber))
                {
                    employees = ListEmployeesForClockNumber(personnelNumber);
                }
                else
                {
                    employees = ListEmployeesForName(searchEntryText);
                }

                if (AutoSelect && employees.Count == 1) // Make it the selected employee.
                {
                    EmployeeSearchResult selectedEmployee = employees[0];
                    _employeeGuid = selectedEmployee.EmployeeGuid;

                    UpdateControlState();

                    ValueChanged.InvokeAsync(_employeeGuid);

                    isDisplay = true;
                }
                else
                {
                    isDisplay = false;

                    // Show the search results.
                    gridData = employees;
                    showGrid = true;
                }
            }
        }

        private void ChangeEmployee()
        {
            // This is called when the change button is clicked

            searchEntryText = string.Empty;
            isDisplay = false;
            showCancel = true;
        }

        private async Task OnSearchEntryCreated(Object args)
        {
            if (_employeeGuid != null || SetFocus) // Only set the focus if the user is changing the selected employee, or if the SetFocus parameter is set to true
            {
                await Task.Delay(100);  // Not sure why we have to wait just a bit. Focus setting won't work unless we do.
                await theSearchEntry.FocusAsync();
            }
        }

        private void CancelChange()
        {
            // This is called when the cancel button is clicked

            showCancel = false;

            UpdateControlState();
        }

        public void ClearEmployee()
        {
            // This is called when the clear button is clicked

            _employeeGuid = null;
            searchEntryText = string.Empty;

            UpdateControlState();

            ValueChanged.InvokeAsync(_employeeGuid);
            CascadedEditContext?.NotifyFieldChanged(_fieldIdentifier);  // If this component is contained in an EditForm, notify it of the change
        }

        private List<EmployeeSearchResult> ListEmployeesForName(string name)
        {
            string lastName = string.Empty;
            string firstName = string.Empty;

            if (name.Contains(","))
            {
                string[] names = name.Split(",".ToCharArray());
                lastName = names[0].Trim();
                firstName = names[1].Trim();
            }
            else
            {
                lastName = name.Trim();
                
            }

            List<Employee> employees;

            if (RetrieveNonActiveEmployees)
            {
                employees = EmployeeHelper.ListByName(firstName, lastName, includeInactive: true, AppSettings.CorporateDirectoryConnectionString);
            }
            else
            {
                employees = EmployeeHelper.ListByName(firstName, lastName, includeInactive: false, AppSettings.CorporateDirectoryConnectionString);
            }

            List<EmployeeSearchResult> results = GetEmployeeSearchResults(employees);

            return results;
        }

        private List<EmployeeSearchResult> ListEmployeesForClockNumber(int clockNumber)
        {
            Employee emp;

            if (!RetrieveNonActiveEmployees)
            {
                emp = EmployeeHelper.GetForClockNumber(clockNumber, includeInactive: true, AppSettings.CorporateDirectoryConnectionString);
            }
            else
            {
                emp = EmployeeHelper.GetForClockNumber(clockNumber, includeInactive: false, AppSettings.CorporateDirectoryConnectionString);
            }

            List<Employee> employees = new List<Employee>();
            if (emp != null)
            {
                employees.Add(emp);
            }

            List<EmployeeSearchResult> results = GetEmployeeSearchResults(employees);

            return results;
        }

        private List<EmployeeSearchResult> GetEmployeeSearchResults(List<Employee> employees)
        {
            // Convert CorporateDirectory employee records to search result records used by this component

            // working variables for loops
            Employee dr;
            Employee drCompare;
            bool foundDuplicate;
            string fullName;
            string fullNameCompare;
            string text;

            List<EmployeeSearchResult> results = new List<EmployeeSearchResult>();

            for (int i = 0; i < employees.Count; i++)
            {
                dr = employees[i];
                foundDuplicate = false;

                // Include employment status if applicable
                string employmentStatus = dr.EmploymentStatus;
                string employmentStatusText = dr.EmploymentStatusText;

                fullName = GetFullName(dr.FirstName, dr.LastName, dr.NickName);

                text = fullName;

                if (employmentStatus != "3") // Active
                {
                    text += " -" + employmentStatusText + "-";
                }

                // Look for others with the same name. If there are others with same name, then include their email address in the Text for the result
                for (int j = 0; j < employees.Count; j++)
                {
                    if (j != i)
                    {
                        drCompare = employees[j];

                        fullNameCompare = GetFullName(drCompare.FirstName, drCompare.LastName, drCompare.NickName);
                        if (fullName == fullNameCompare)
                        {
                            foundDuplicate = true;
                            break;
                        }
                    }
                }

                if (foundDuplicate)
                {
                    if (dr.EmailAddress != string.Empty)
                    {
                        text += " (" + dr.EmailAddress + ")";
                    }
                    else
                    {
                        text += " (NO EMAIL ADDRESS ON FILE)";
                    }
                }

                EmployeeSearchResult result = new EmployeeSearchResult();
                result.EmployeeGuid = dr.EmployeeGuid;
                result.Text = text;
                result.PositionText = dr.PositionText;
                result.OrgLevel4Text = dr.OrgLevel4Text;
                results.Add(result);
            }

            return results;
        }

        private void UpdateControlState()
        {
            // This gets called anytime the selected employee is changed, and we need to update the state of the component to reflect the change.

            if (_employeeGuid.HasValue)
            {
                Employee emp = EmployeeHelper.GetForEmployeeGuid(_employeeGuid.Value, AppSettings.CorporateDirectoryConnectionString);
                nameDisplayText = GetFullName(emp.FirstName, emp.LastName, emp.NickName);

                isDisplay = true;
            }
            else
            {
                nameDisplayText = string.Empty;

                isDisplay = false;
            }

            showGrid = false;
        }

        private string GetFullName(string firstName, string lastName, string nickName)
        {
            string fullName = EmployeeHelper.GetFullName(firstName, lastName, nickName);

            return fullName;
        }


    }
}
