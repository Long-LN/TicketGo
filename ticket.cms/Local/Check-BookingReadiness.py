"""Read-only dependency/schema check for the approved local booking journey."""
import importlib.util
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parent
spec = importlib.util.spec_from_file_location('booking_dependency_readiness', ROOT/'Check-Readiness.py')
dependency = importlib.util.module_from_spec(spec)
spec.loader.exec_module(dependency)


def check(vnpay_offline=False, vnpay_auto_issue=False, vouchers=False, vietqr_fixture=False, sepay_live=False):
    report = dependency.check(seed_media=False)
    required = {
        'LocalWeb_Order_Execute', 'LocalWeb_Order_CreateOrder', 'LocalWeb_Order_CancelOrder', 'LocalWeb_Order_GetOwnOrder',
        'LocalWeb_Order_GetOwnOrders', 'LocalWeb_Order_GetAdminOrders', 'LocalWeb_Order_ConfirmLocalOrder',
        'LocalWeb_Order_RevokeTicket', 'LocalWeb_OrderJson', 'LocalWeb_UtcNow',
        'LocalWeb_CancellationEligibility', 'LocalWeb_Cancellation_GetOwnOrders',
        'LocalWeb_Cancellation_Request', 'LocalWeb_Cancellation_GetAdminRequests', 'LocalWeb_Cancellation_Decide',
        'LocalWeb_Booking_GetSnapshot', 'LocalWeb_Booking_ReplaceSelection', 'LocalWeb_Booking_Release',
        'LocalWeb_Booking_ExpireHolds', 'LocalWeb_Gate_FindCredential', 'LocalWeb_Gate_CreateSession',
        'LocalWeb_Gate_Logout', 'LocalWeb_Gate_GetSchedules', 'LocalWeb_Gate_Execute',
        'LocalWeb_Gate_GetGrants', 'LocalWeb_Gate_SetGrant', 'LocalWeb_GateStaff'
    }
    required_versions = {'21', '22', '23', '35'}
    if vouchers:
        required_versions.update({'26','27','28','29','30'})
        required.update({'SP_About_Get','LocalWeb_CustomerProfile_Get','LocalWeb_CustomerProfile_Credential','LocalWeb_CustomerProfile_Update','LocalWeb_CustomerProfile_Password',
                         'LocalWeb_Gate_Read','LocalWeb_Voucher_Preview','LocalWeb_VoucherAllowed','LocalWeb_VoucherDiscount','LocalWeb_Order_CreateVoucherOrder','LocalWeb_Order_ExecuteVoucher',
                         'CMS_SP_Voucher_Save','CMS_SP_Voucher_GetById','CMS_SP_Voucher_GetList','CMS_SP_Voucher_GetUsageHistory','CMS_SP_Voucher_GetAudienceMembers','CMS_SP_Voucher_ChangeStatus','CMS_SP_Voucher_Delete','CMS_SP_Voucher_ToggleVisible'})
    if vnpay_offline or vnpay_auto_issue:
        required_versions.add('24')
        required.update({'LocalWeb_Vnpay_CreateAttempt', 'LocalWeb_Vnpay_RecordReceipt', 'LocalWeb_Vnpay_GetOwnAttempt', 'LocalWeb_Vnpay_GetAdminAttempt', 'LocalWeb_Vnpay_AttemptJson'})
    if vnpay_auto_issue:
        required_versions.add('25')
        required.update({'LocalWeb_Vnpay_CreateAutoAttempt', 'LocalWeb_Vnpay_RecordReceiptAndIssue'})
    if vietqr_fixture or sepay_live:
        required_versions.update({'30', '31', '32'})
        required.update({'LocalWeb_VietQr_GetOwn', 'LocalWeb_VietQr_Eligible', 'LocalWeb_VietQr_Json'})
    if vietqr_fixture:
        required.update({'LocalWeb_VietQr_Prepare', 'LocalWeb_VietQr_RecordFixture'})
    if sepay_live:
        required_versions.update({'33', '34'})
        required.update({'LocalWeb_VietQr_PrepareLive', 'LocalWeb_VietQr_RecordLive',
                         'LocalWeb_Sepay_ReadCursor', 'LocalWeb_Sepay_SaveCursor',
                         'LocalWeb_Order_CreateSepayOrder', 'LocalWeb_Order_ExecutePayment'})
    if report['database']['status'] == 'READY':
        try:
            versions = set(report['database']['business_versions'])
            rows = dependency.local_db.mysql_query("SELECT ROUTINE_NAME FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local';").splitlines()
            missing = sorted(required-set(rows))
            voucher_menu_ready = not vouchers or ('9' in report['database']['admin_versions'] and dependency.local_db.mysql_query("SELECT COUNT(*) FROM cms_admin_local.AdminFunctions WHERE ActionName='VoucherManagement' AND IsActive;") == '1')
            report['booking_schema'] = {'status':'READY' if required_versions.issubset(versions) and not missing else 'FAIL',
                                        'required_versions':sorted(required_versions, key=int), 'missing_routines':missing}
            if vouchers:
                report['booking_schema']['voucher_navigation_ready'] = voucher_menu_ready
                if not voucher_menu_ready: report['booking_schema']['status'] = 'FAIL'
        except Exception as error:
            report['booking_schema'] = {'status':'FAIL','error_type':type(error).__name__}
    else:
        report['booking_schema'] = {'status':'FAIL','step':'database_not_ready'}
    if report['booking_schema']['status'] != 'READY': report['result'] = 'FAIL'
    return report


if __name__ == '__main__':
    import argparse
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--vnpay-offline', action='store_true', help='Require VNPAY offline version24 and all five routines.')
    parser.add_argument('--vnpay-auto-issue', action='store_true', help='Require automatic offline issuance version25 and its routines.')
    parser.add_argument('--vouchers', action='store_true', help='Require approved web-completion versions26-30 and voucher transaction routines.')
    parser.add_argument('--vietqr-fixture', action='store_true', help='Require the local VietQR fixture migration and routines.')
    parser.add_argument('--sepay-live', action='store_true', help='Check local dependencies for SePay. This check does not contact SePay.')
    options = parser.parse_args()
    result = check(vnpay_offline=options.vnpay_offline, vnpay_auto_issue=options.vnpay_auto_issue,
                   vouchers=options.vouchers, vietqr_fixture=options.vietqr_fixture, sepay_live=options.sepay_live)
    (ROOT/'.runtime/booking-readiness.json').write_text(json.dumps(result,indent=2)+'\n',encoding='utf-8')
    print(json.dumps(result))
    raise SystemExit(0 if result['result']=='PASS' else 1)
