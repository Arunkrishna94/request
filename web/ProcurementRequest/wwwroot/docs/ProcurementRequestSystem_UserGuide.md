# Procurement Request System - User Guide

## Table of Contents
1. [Introduction](#introduction)
2. [Getting Started](#getting-started)
3. [Dashboard Overview](#dashboard-overview)
4. [Creating a New Procurement Request](#creating-a-new-procurement-request)
5. [Managing Request Items](#managing-request-items)
6. [Approval Process](#approval-process)
7. [PO Creation](#po-creation)
8. [Tracking Requests](#tracking-requests)
9. [Admin Functions](#admin-functions)
10. [Security Best Practices](#security-best-practices)
11. [Troubleshooting](#troubleshooting)

## Introduction

The Procurement Request System is a comprehensive web application designed to streamline the procurement process within your organization. This system allows users to create, manage, approve, and track procurement requests from initiation to completion. The application follows a structured workflow that ensures proper authorization, documentation, and tracking of all procurement activities.

### Key Features

- **Intuitive Request Creation**: Easy-to-use interface for creating detailed procurement requests
- **Item Management**: Add multiple items to a single request with detailed specifications
- **Multi-level Approval Workflow**: Configurable approval chains based on organizational hierarchy
- **Real-time Status Tracking**: Monitor the progress of requests through the approval process
- **PO Generation**: Seamless transition from approved requests to Purchase Order creation
- **Reporting and Analytics**: Comprehensive reporting capabilities for procurement activities
- **Role-based Access Control**: Secure access based on user roles and responsibilities

## Getting Started

### System Access

1. Open your web browser and navigate to the Procurement Request System URL
2. The system uses your corporate credentials for authentication
3. Upon successful login, you will be directed to the system dashboard

### User Roles

The system supports several user roles, each with specific permissions:

- **Requestor**: Can create and submit procurement requests
- **Approver**: Reviews and approves/rejects requests based on authority level
- **Buyer**: Processes approved requests and creates Purchase Orders
- **Finance Reviewer**: Reviews financial aspects of requests
- **Administrator**: Manages system settings, user roles, and master data

## Dashboard Overview

The dashboard is your central hub for all procurement activities. It provides quick access to:

- **Requisitions to Approve**: Displays requests awaiting your approval with notification badges
- **Awaiting PO Creation**: Shows approved requests that need Purchase Orders (for Buyers)
- **My Requisitions**: Lists all requests you have created
- **Requisition List**: Comprehensive list of all requests you have access to

Each card on the dashboard provides a quick count of items requiring attention and direct links to the relevant sections.

## Creating a New Procurement Request

### Starting a New Request

1. From the dashboard, click on "Create New Request" or navigate to the Request page
2. The system will display the request form with multiple tabs

### Request Header Information

1. Select the appropriate **Plant** from the dropdown menu
2. Choose the **Buyer** responsible for this procurement
3. Select the **Vendor** from the list or search by name/number
4. Choose the appropriate **Currency** for the request
5. Fill in the shipping address information (use default or enter manually)
6. Add any general notes or instructions in the comments section

### Adding Items to Your Request

1. Click the "Add New Item" button in the navigation bar
2. Fill in the required item details:
   - Item description
   - Quantity
   - Unit price
   - Required delivery date
   - Cost center
   - GL account
3. Add any item-specific notes or attachments
4. Click "Save" to add the item to your request
5. Repeat for additional items

### Submitting the Request

1. Review all request details and items for accuracy
2. Click "Submit For Approval" to initiate the approval workflow
3. The system will validate all required fields before submission
4. Upon successful submission, the request status will change to "Awaiting Approval"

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

## Approval Process

### Approval Workflow

Requests follow a predefined approval workflow based on:
- Request value
- Plant-specific approval hierarchy
- Cost center ownership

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

### Resubmitting Rejected Requests

If your request is rejected:
1. Review the rejection comments
2. Make necessary changes to the request or items
3. Click "Submit For Approval" to restart the approval process

## PO Creation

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

## Tracking Requests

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

## Admin Functions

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

## Security Best Practices

### Password Management

- Use strong, unique passwords
- Change passwords regularly
- Never share your credentials with others

### Data Protection

- Always log out when leaving your workstation
- Verify request details before submission
- Report any suspicious activities to your system administrator

### Access Control

- Only access information necessary for your role
- Do not attempt to approve requests outside your authority
- Follow your organization's data handling policies

## Troubleshooting

### Common Issues

1. **Request Submission Errors**
   - Verify all required fields are completed
   - Check for any validation errors highlighted in red
   - Ensure item details are complete and accurate

2. **Approval Delays**
   - Check the current approval status in the request details
   - Verify the appropriate approvers are available
   - Contact your administrator if a request is stuck in the workflow

3. **System Access Issues**
   - Clear browser cache and cookies
   - Verify network connectivity
   - Contact IT support if problems persist

### Getting Help

For additional assistance:
- Refer to this user guide
- Contact your system administrator
- Submit a support ticket through the IT helpdesk

---

*This document was last updated on June 27, 2025*
