# Procurement Request System
# User Training Manual

**Version 1.0**  
**June 27, 2025**

---

## Table of Contents

1. [Introduction](#introduction)
2. [System Access and Security](#system-access-and-security)
3. [Dashboard Navigation](#dashboard-navigation)
4. [Creating a Procurement Request](#creating-a-procurement-request)
5. [Managing Request Items](#managing-request-items)
6. [Approval Workflow](#approval-workflow)
7. [PO Creation Process](#po-creation-process)
8. [Request Tracking and Reporting](#request-tracking-and-reporting)
9. [Administrator Functions](#administrator-functions)
10. [Troubleshooting and Support](#troubleshooting-and-support)

---

## Introduction

### Purpose of the System

The Procurement Request System is an enterprise application designed to streamline and automate the procurement process within your organization. This system enables users to create, manage, approve, and track procurement requests through a standardized workflow, ensuring compliance with organizational policies and providing transparency throughout the procurement lifecycle.

### Key Benefits

- **Process Standardization**: Enforces consistent procurement practices across the organization
- **Approval Transparency**: Provides clear visibility into the approval status and history
- **Reduced Processing Time**: Automates notifications and workflow transitions
- **Cost Control**: Enables better tracking and management of procurement expenditures
- **Audit Trail**: Maintains comprehensive records of all procurement activities
- **Integration**: Connects with other enterprise systems for seamless data flow

### User Roles and Responsibilities

| Role | Primary Responsibilities |
|------|--------------------------|
| **Requestor** | Creates and submits procurement requests |
| **Cost Center Owner** | Reviews and approves requests charged to their cost center |
| **Approver** | Reviews and approves/rejects requests based on authority level |
| **Buyer** | Processes approved requests and creates Purchase Orders |
| **Finance Reviewer** | Validates financial aspects of procurement requests |
| **Administrator** | Manages system configuration, user roles, and master data |

---

## System Access and Security

### Accessing the System

1. Open your web browser (Chrome, Edge, or Firefox recommended)
2. Navigate to the Procurement Request System URL
3. The system uses your corporate credentials for authentication
4. For security reasons, the system will automatically log you out after 30 minutes of inactivity

### Security Best Practices

- Always log out when leaving your workstation
- Do not share your login credentials with others
- Regularly verify your approval authority limits
- Report any suspicious activities to your system administrator
- Only access information necessary for your role

---

## Dashboard Navigation

### Home Page Overview

The dashboard serves as your central hub for procurement activities, providing quick access to:

- **Requisitions to Approve**: Displays requests awaiting your approval with notification badges
- **Awaiting PO Creation**: Shows approved requests that need Purchase Orders (for Buyers)
- **My Requisitions**: Lists all requests you have created
- **Requisition List**: Comprehensive list of all requests you have access to

### Navigation Menu

The main navigation menu provides access to all system functions:

- **Home**: Returns to the dashboard
- **My Requests**: View and manage your requests
- **Request List**: Access the comprehensive request list
- **Admin**: Access administrative functions (if authorized)
- **User Profile**: View and update your user information

### Notification System

The system provides notifications for:

- New requests requiring your approval
- Status changes to your submitted requests
- Approaching deadlines for pending actions
- System announcements and maintenance alerts

---

## Creating a Procurement Request

### Starting a New Request

1. From the dashboard, click on "Create New Request" or navigate to the Request page
2. The system will display the request form with multiple tabs for organizing information

### Completing the Request Header

1. **Plant Selection**: Choose the appropriate plant from the dropdown menu
2. **Buyer Assignment**: Select the buyer responsible for this procurement
3. **Vendor Information**: Choose the vendor from the list or search by name/number
4. **Currency Selection**: Select the appropriate currency for the request
5. **Shipping Information**: Use the default address or enter a manual shipping address
6. **Comments**: Add any general notes or instructions relevant to the entire request

### Adding Request Items

1. Click the "Add New Item" button in the navigation bar
2. Complete the item form with the following information:
   - **Item Description**: Detailed description of the item being requested
   - **Quantity**: Number of units needed
   - **Unit Price**: Cost per unit
   - **Required Delivery Date**: When the item is needed
   - **Cost Center**: The cost center to be charged
   - **GL Account**: The general ledger account for proper accounting
3. Click "Save" to add the item to your request
4. Repeat for additional items as needed

### Account Distribution

For items requiring split accounting:

1. Navigate to the item's account distribution section
2. Click "Add Account" to create multiple accounting entries
3. Specify the percentage or amount for each accounting entry
4. Ensure the total distribution equals 100% of the item value

### Submitting the Request

1. Review all request details and items for accuracy
2. Click "Submit For Approval" to initiate the approval workflow
3. The system will validate all required fields before submission
4. Upon successful submission, the request status will change to "Awaiting Approval"

---

## Managing Request Items

### Viewing Items

1. Navigate to the request details page
2. The items tab displays all items associated with the request
3. Each item shows key information including description, quantity, price, and status

### Editing Items

1. Open the request in edit mode (only available for draft requests)
2. Click on the item tab to view the item details
3. Make necessary changes to the item information
4. Click "Save" to update the item

### Adding New Items

1. From the request details page, click the "Add New Item" button in the navigation bar
2. Complete the item form with all required details
3. Click "Save" to add the item to the request

### Deleting Items

1. Open the request in edit mode
2. Navigate to the items list
3. Click the delete icon next to the item you wish to remove
4. Confirm the deletion when prompted

---

## Approval Workflow

### Understanding the Approval Process

Requests follow a predefined approval workflow based on:
- Total request value
- Plant-specific approval hierarchy
- Cost center ownership
- Special approval requirements (e.g., IT, legal, environmental)

The typical approval flow includes:
1. Cost Center Owner approval
2. Department Manager approval
3. Director approval (for higher value requests)
4. VP/Executive approval (for high-value requests)
5. Finance review
6. Buyer review

### Approving Requests

As an approver:
1. Access requests awaiting your approval from the dashboard or "Requisitions to Approve" section
2. Review the request details, items, and any attachments
3. Enter approval comments (optional)
4. Click "Approve" to move the request to the next approval level

### Rejecting Requests

If a request requires changes:
1. Review the request details
2. Enter rejection comments (required) explaining the reason for rejection
3. Click "Reject" to return the request to the requestor for modification

### Tracking Approval Status

1. Open the request details page
2. View the approval status section to see:
   - Current approval stage
   - Completed approvals with timestamps
   - Pending approvers
   - Any rejection history

### Resubmitting Rejected Requests

If your request is rejected:
1. Review the rejection comments
2. Make necessary changes to the request or items
3. Click "Submit For Approval" to restart the approval process

---

## PO Creation Process

### Processing Approved Requests

For Buyers:
1. Access requests awaiting PO creation from the dashboard or "Awaiting PO Creation" section
2. Review the approved request details
3. Enter the PO Number in the designated field
4. Click "PO Created" to mark the request as complete

### Updating PO Information

If corrections are needed:
1. Navigate to the completed request
2. Update the PO Number field
3. Click "Correct" to save the changes

### PO Status Tracking

The system tracks the following PO statuses:
- **Awaiting PO Creation**: Request approved but PO not yet created
- **PO Created**: PO has been generated and assigned
- **Completed**: Request fully processed and closed

---

## Request Tracking and Reporting

### My Requisitions

1. Access "My Requisitions" from the dashboard or navigation menu
2. View all requests you have created
3. Filter by status, date range, or other criteria
4. Click "Details" to view complete request information

### Requisition List

For users with appropriate permissions:
1. Access "Requisition List" from the dashboard or navigation menu
2. View all requests for plants you are responsible for
3. Use advanced filtering options to find specific requests
4. Export results to Excel for further analysis

### Status Definitions

| Status | Description |
|--------|-------------|
| **Draft** | Request created but not yet submitted |
| **Awaiting Cost Center Owner Approval** | First level approval pending |
| **Awaiting Department Manager Approval** | Second level approval pending |
| **Awaiting Director Approval** | Third level approval pending |
| **Awaiting VP/Executive Approval** | Final level approval pending |
| **Awaiting Finance Review** | Financial validation pending |
| **Awaiting Buyer Review** | Procurement review pending |
| **Awaiting PO Creation** | Approved and waiting for PO |
| **Completed** | Request fully processed with PO |
| **Rejected** | Request rejected by an approver |
| **Cancelled** | Request cancelled by requestor |
| **Awaiting Resubmission** | Rejected request being modified |

---

## Administrator Functions

### Plant Approver Management

For administrators:
1. Navigate to the Admin section
2. Select "Plant Approver Management"
3. Configure approval hierarchies for each plant
4. Assign approvers to specific approval levels

### Cost Center Management

1. Navigate to the Admin section
2. Select "Cost Center Management"
3. Manage cost center information and ownership
4. Associate cost centers with specific plants and departments

### User Role Management

1. Access the Admin section
2. Select "User Management"
3. Assign or modify user roles and permissions
4. Configure approval authority limits

### System Configuration

Administrators can configure:
- Approval thresholds
- Email notification templates
- System-wide settings
- Integration parameters with other systems

---

## Troubleshooting and Support

### Common Issues and Solutions

#### Request Submission Errors
- Verify all required fields are completed
- Check for any validation errors highlighted in red
- Ensure item details are complete and accurate

#### Approval Delays
- Check the current approval status in the request details
- Verify the appropriate approvers are available
- Contact your administrator if a request is stuck in the workflow

#### System Access Issues
- Clear browser cache and cookies
- Verify network connectivity
- Contact IT support if problems persist

### Getting Help

For additional assistance:
- Refer to this user guide
- Contact your system administrator
- Submit a support ticket through the IT helpdesk

### Feedback and Improvement

We value your feedback on the Procurement Request System:
- Use the feedback form accessible from the Help menu
- Participate in user surveys when available
- Submit enhancement requests through your system administrator

---

*This document is maintained by the Procurement Systems Team*  
*For questions or support, contact: procurement.systems@company.com*
